#nullable enable
using resume_model.Data; // ← your ApplicationDbContext namespace
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using resume_model.Models;
using System.Text.Json;

namespace resume_model.Controllers
{
    public class ResumeMatcherController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _config;
        private readonly ILogger<ResumeMatcherController> _logger;
        private readonly IWebHostEnvironment _env;
        private readonly ApplicationdbContext _db; // ← NEW

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition =
                System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        public ResumeMatcherController(
            IHttpClientFactory httpClientFactory,
            IConfiguration config,
            ILogger<ResumeMatcherController> logger,
            IWebHostEnvironment env,
            ApplicationdbContext db) // ← NEW
        {
            _httpClientFactory = httpClientFactory;
            _config = config;
            _logger = logger;
            _env = env;
            _db = db; // ← NEW
        }

        // ── Helper: load DB resumes for the left panel ────────────────────
        private async Task<List<DbResume>> GetDbResumesAsync()
        {
            return await _db.InfoTable
                .Where(x => x.ResumeData != null && x.ResumeData.Length > 0)
                .Select(x => new DbResume
                {
                    Id = x.Id,
                    ResumeFileName = x.ResumeFileName ?? "",
                    ResumeContentType = x.ResumeContentType ?? "application/pdf"
                })
                .ToListAsync();
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            return View(new ResumeMatcherViewModel
            {
                Threshold = 40,
                DbResumes = await GetDbResumesAsync()
            });
        }

        // ── Serve resume bytes from DB (so JS can fetch as Blob) ──────────
        [HttpGet]
        public async Task<IActionResult> ServeDbResume(int id)
        {
            var record = await _db.InfoTable.FindAsync(id);
            if (record?.ResumeData == null || record.ResumeData.Length == 0)
                return NotFound();

            return File(record.ResumeData,
                        record.ResumeContentType ?? "application/pdf",
                        record.ResumeFileName ?? $"resume_{id}.pdf");
        }

        [HttpPost]
        [RequestSizeLimit(104_857_600)]
        [RequestFormLimits(MultipartBodyLengthLimit = 104_857_600)]
        public async Task<IActionResult> Analyze(ResumeMatcherInput input)
        {
            var dbResumes = await GetDbResumesAsync();

            if (string.IsNullOrWhiteSpace(input.JdText))
                return ErrorView(input, "Job Description is required.", dbResumes);

            if (input.Resumes == null || input.Resumes.Count == 0)
                return ErrorView(input, "Please upload at least one resume.", dbResumes);

            var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads");
            Directory.CreateDirectory(uploadsFolder);

            using var form = new MultipartFormDataContent();
            form.Add(new StringContent(input.JdText), "jd_text");
            form.Add(new StringContent(input.Threshold.ToString()), "threshold");

            var savedFiles = new Dictionary<string, (string SavedName, string PublicUrl)>(
                StringComparer.OrdinalIgnoreCase);

            foreach (var file in input.Resumes)
            {
                if (file == null || file.Length == 0) continue;

                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (ext != ".pdf" && ext != ".docx" && ext != ".txt")
                {
                    _logger.LogWarning("Skipping unsupported file: {Name}", file.FileName);
                    continue;
                }

                var safeOriginal = Path.GetFileNameWithoutExtension(file.FileName)
                    .Replace(" ", "_").Replace("..", "_");
                var uniqueName = $"{safeOriginal}_{Guid.NewGuid():N}{ext}";
                var savePath = Path.Combine(uploadsFolder, uniqueName);

                await using (var fs = new FileStream(savePath, FileMode.Create))
                    await file.CopyToAsync(fs);

                var publicUrl = Url.Content($"~/uploads/{uniqueName}");
                savedFiles[file.FileName] = (uniqueName, publicUrl!);

                var sc = new StreamContent(System.IO.File.OpenRead(savePath));
                sc.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(
                    ext == ".pdf" ? "application/pdf" :
                    ext == ".docx" ? "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
                                   : "text/plain");
                form.Add(sc, "files", file.FileName);
            }

            if (savedFiles.Count == 0)
                return ErrorView(input, "No valid files were found (PDF/DOCX/TXT only).", dbResumes);

            var baseUrl = _config["FlaskApi:BaseUrl"]?.TrimEnd('/');
            if (string.IsNullOrWhiteSpace(baseUrl))
                return ErrorView(input, "Python API URL not configured.", dbResumes);

            try
            {
                var client = _httpClientFactory.CreateClient("PythonApi");
                var response = await client.PostAsync($"{baseUrl}/api/analyze-batch", form);
                var rawJson = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                    return ErrorView(input,
                        $"Python API error ({(int)response.StatusCode}): {TryExtractErrorMessage(rawJson)}",
                        dbResumes);

                var apiResult = JsonSerializer.Deserialize<BatchApiResponse>(rawJson, _jsonOptions);
                if (apiResult == null)
                    return ErrorView(input, "Empty/unparseable response from API.", dbResumes);

                foreach (var r in apiResult.Results)
                {
                    if (savedFiles.TryGetValue(r.File, out var fi))
                    {
                        r.SavedFileName = fi.SavedName;
                        r.PublicUrl = fi.PublicUrl;
                    }
                    else
                    {
                        r.SavedFileName = r.File;
                        r.PublicUrl = Url.Content($"~/uploads/{r.File}") ?? "#";
                    }

                    r.Name = NullOrEmpty(r.Name) ? "Name Not Found" : r.Name;
                    r.Email = NullOrEmpty(r.Email) ? "Not mentioned" : r.Email;
                    r.Phone = NullOrEmpty(r.Phone) ? "Not mentioned" : r.Phone;
                    r.CandidateType = NullOrEmpty(r.CandidateType) ? "Unknown" : r.CandidateType;
                    r.Domain = NullOrEmpty(r.Domain) ? "Unknown" : r.Domain;
                    r.JdDomain = NullOrEmpty(r.JdDomain) ? "Unknown" : r.JdDomain;
                    r.Experience = NullOrEmpty(r.Experience) ? "Not determinable" : r.Experience;
                    r.Education = NullOrEmpty(r.Education) ? "Not mentioned" : r.Education;
                    r.Internship = NullOrEmpty(r.Internship) ? "Not mentioned" : r.Internship;
                    r.Projects = NullOrEmpty(r.Projects) ? "Not mentioned" : r.Projects;
                    r.StayingLocation = NullOrEmpty(r.StayingLocation) ? "Not mentioned" : r.StayingLocation;
                    r.Locations = NullOrEmpty(r.Locations) ? "Not mentioned" : r.Locations;
                    r.Tier = NullOrEmpty(r.Tier) ? "❌ Not Matched" : r.Tier;
                    r.TierDescription = r.TierDescription ?? "";
                    r.DomainSwitchLabel = r.DomainSwitch
                        ? $"Yes ({r.DomainSwitchFrom} → {r.Domain})" : "No";
                    r.DomainSwitchFrom = r.DomainSwitchFrom ?? "";
                    r.CareerBreakDetail = NullOrEmpty(r.CareerBreakDetail) ? "No career break detected" : r.CareerBreakDetail;
                    r.EmploymentGapDetail = NullOrEmpty(r.EmploymentGapDetail) ? "No employment gap detected" : r.EmploymentGapDetail;
                    r.WrongProfile = false;
                    r.MatchedSkills ??= new();
                    r.MissingSkills ??= new();
                    r.AffindaSkills ??= new();
                    r.SkillGapDetail = r.SkillGapDetail ?? "";
                    r.Summary = r.Summary ?? "";

                    if (NullOrEmpty(r.Status))
                        r.Status = (r.DomainMismatch || r.WrongProfile)
                            ? "NOT MATCHED (DOMAIN MISMATCH)"
                            : (r.RawScore >= input.Threshold ? "MATCHED" : "NOT MATCHED");
                }

                return View("Index", new ResumeMatcherViewModel
                {
                    JdText = input.JdText,
                    Threshold = input.Threshold,
                    ApiResult = apiResult,
                    DbResumes = dbResumes
                });
            }
            catch (HttpRequestException ex)
            {
                return ErrorView(input, $"Could not reach Python API: {ex.Message}", dbResumes);
            }
            catch (TaskCanceledException ex)
            {
                return ErrorView(input, $"Request timed out: {ex.Message}", dbResumes);
            }
            catch (JsonException ex)
            {
                return ErrorView(input, $"JSON parse error: {ex.Message}", dbResumes);
            }
            catch (Exception ex)
            {
                return ErrorView(input, $"Unexpected error: {ex.Message}", dbResumes);
            }
        }

        [HttpGet]
        public IActionResult DownloadResume(string savedFileName, string originalName)
        {
            if (string.IsNullOrWhiteSpace(savedFileName)) return BadRequest();
            var safeName = Path.GetFileName(savedFileName);
            var uploadsPath = Path.Combine(_env.WebRootPath, "uploads", safeName);
            if (!System.IO.File.Exists(uploadsPath)) return NotFound();

            var ext = Path.GetExtension(safeName).ToLowerInvariant();
            var contentType = ext switch
            {
                ".pdf" => "application/pdf",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                ".txt" => "text/plain",
                _ => "application/octet-stream"
            };
            return PhysicalFile(uploadsPath, contentType,
                string.IsNullOrWhiteSpace(originalName) ? safeName : Path.GetFileName(originalName));
        }

        [HttpGet]
        public async Task<IActionResult> HealthCheck()
        {
            var baseUrl = _config["FlaskApi:BaseUrl"]?.TrimEnd('/');
            if (string.IsNullOrWhiteSpace(baseUrl))
                return Json(new { status = "error", message = "FlaskApi:BaseUrl not set" });
            try
            {
                var client = _httpClientFactory.CreateClient("PythonApi");
                var resp = await client.GetAsync($"{baseUrl}/api/health");
                return Json(new { status = resp.IsSuccessStatusCode ? "ok" : "error", baseUrl });
            }
            catch (Exception ex)
            {
                return Json(new { status = "error", message = ex.Message });
            }
        }

        private IActionResult ErrorView(ResumeMatcherInput input, string msg,
            List<DbResume>? dbResumes = null) =>
            View("Index", new ResumeMatcherViewModel
            {
                JdText = input.JdText,
                Threshold = input.Threshold,
                ErrorMsg = msg,
                DbResumes = dbResumes ?? new()
            });

        private static bool NullOrEmpty(string? s) => string.IsNullOrWhiteSpace(s);

        private static string TryExtractErrorMessage(string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("error", out var err))
                    return err.GetString() ?? json;
            }
            catch { }
            return json.Length > 300 ? json[..300] + "…" : json;
        }
    }
}