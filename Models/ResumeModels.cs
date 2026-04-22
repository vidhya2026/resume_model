#nullable enable
using System.Text.Json;
using System.Text.Json.Serialization;

namespace resume_model.Models
{
    // ── DB Resume (from FormEnquiry database) ─────────────────────────────
    public class DbResume
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Email { get; set; } = "";
        public string Phone { get; set; } = "";
        public string ResumeFileName { get; set; } = "";
        public string ResumeContentType { get; set; } = "";
        public byte[] ResumeData { get; set; } = Array.Empty<byte>();
    }

    // ── Not-matched feedback from Python API ──────────────────────────────
    public class NotMatchedFeedback
    {
        [JsonPropertyName("why_not_matched")]
        public List<string> WhyNotMatched { get; set; } = new();

        [JsonPropertyName("resume_best_fit_domain")]
        public string ResumeBestFitDomain { get; set; } = "";

        [JsonPropertyName("resume_best_fit_level")]
        public string ResumeBestFitLevel { get; set; } = "";

        [JsonPropertyName("recommendation")]
        public string Recommendation { get; set; } = "";
    }

    public class NearMissDetail
    {
        [JsonPropertyName("is_near_miss")]
        public bool IsNearMiss { get; set; }

        [JsonPropertyName("score")]
        public double Score { get; set; }

        [JsonPropertyName("threshold")]
        public double Threshold { get; set; }

        [JsonPropertyName("gap")]
        public double Gap { get; set; }

        [JsonPropertyName("reasons")]
        public List<string> Reasons { get; set; } = new();

        [JsonPropertyName("suggestions")]
        public List<string> Suggestions { get; set; } = new();

        [JsonPropertyName("recommendation")]
        public string Recommendation { get; set; } = "";
    }

    public class ResumeResult
    {
        [JsonPropertyName("file")]
        public string File { get; set; } = "";

        [JsonPropertyName("score")]
        public JsonElement Score { get; set; }

        [JsonPropertyName("display_score")]
        public JsonElement DisplayScore { get; set; }

        [JsonIgnore]
        public bool IsScoreSuppressed =>
            DisplayScore.ValueKind == JsonValueKind.String &&
            (DisplayScore.GetString() ?? "").Trim().ToUpper() == "N/A";

        [JsonIgnore]
        public double RawScore =>
            Score.ValueKind == JsonValueKind.Number ? Score.GetDouble() : 0.0;

        [JsonIgnore]
        public double NumericScore
        {
            get
            {
                if (IsScoreSuppressed) return RawScore;
                if (DisplayScore.ValueKind == JsonValueKind.Number)
                    return DisplayScore.GetDouble();
                if (DisplayScore.ValueKind == JsonValueKind.String)
                {
                    var s = (DisplayScore.GetString() ?? "").Replace("%", "").Trim();
                    if (double.TryParse(s, out var v)) return v;
                }
                return RawScore;
            }
        }

        [JsonIgnore] public string SavedFileName { get; set; } = "";
        [JsonIgnore] public string PublicUrl { get; set; } = "";

        [JsonPropertyName("status")] public string Status { get; set; } = "";
        [JsonPropertyName("tier")] public string Tier { get; set; } = "";
        [JsonPropertyName("tier_description")] public string TierDescription { get; set; } = "";
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        [JsonPropertyName("type")] public string CandidateType { get; set; } = "";
        [JsonPropertyName("candidate_type")]
        public string CandidateTypeFallback { set { if (string.IsNullOrWhiteSpace(CandidateType)) CandidateType = value; } }
        [JsonPropertyName("email")] public string Email { get; set; } = "";
        [JsonPropertyName("phone")] public string Phone { get; set; } = "";
        [JsonPropertyName("experience")] public string Experience { get; set; } = "";
        [JsonPropertyName("resume_domain")] public string Domain { get; set; } = "";
        [JsonPropertyName("domain")]
        public string DomainFallback { set { if (string.IsNullOrWhiteSpace(Domain)) Domain = value; } }
        [JsonPropertyName("jd_domain")] public string JdDomain { get; set; } = "";
        [JsonPropertyName("domain_switch")] public bool DomainSwitch { get; set; }
        [JsonIgnore] public string DomainSwitchLabel { get; set; } = "";
        [JsonPropertyName("domain_switch_from")] public string DomainSwitchFrom { get; set; } = "";
        [JsonPropertyName("career_break")] public bool CareerBreak { get; set; }
        [JsonPropertyName("career_break_detail")] public string CareerBreakDetail { get; set; } = "";
        [JsonPropertyName("employment_gap")] public bool EmploymentGap { get; set; }
        [JsonPropertyName("employment_gap_detail")] public string EmploymentGapDetail { get; set; } = "";
        [JsonPropertyName("education")] public string Education { get; set; } = "";
        [JsonPropertyName("internship")] public string Internship { get; set; } = "";
        [JsonPropertyName("projects")] public string Projects { get; set; } = "";
        [JsonPropertyName("staying_location")] public string StayingLocation { get; set; } = "";
        [JsonPropertyName("work_locations")] public string Locations { get; set; } = "";
        [JsonPropertyName("locations")]
        public string LocationsFallback { set { if (string.IsNullOrWhiteSpace(Locations)) Locations = value; } }
        [JsonPropertyName("companies")] public int CompanyCount { get; set; }
        [JsonPropertyName("company_count")]
        public int CompanyCountFallback { set { if (CompanyCount == 0) CompanyCount = value; } }
        [JsonPropertyName("company_count_estimated")] public bool CompanyCountEstimated { get; set; }
        [JsonPropertyName("matched_skills")] public List<string> MatchedSkills { get; set; } = new();
        [JsonPropertyName("missing_skills")] public List<string> MissingSkills { get; set; } = new();
        [JsonPropertyName("skill_coverage_pct")] public int SkillCoveragePct { get; set; }
        [JsonPropertyName("total_jd_skills")] public int TotalJdSkills { get; set; }
        [JsonPropertyName("skill_gap_detail")] public string SkillGapDetail { get; set; } = "";
        [JsonPropertyName("affinda_skills")] public List<string> AffindaSkills { get; set; } = new();
        [JsonPropertyName("near_miss")] public bool NearMiss { get; set; }
        [JsonPropertyName("domain_mismatch")] public bool DomainMismatch { get; set; }
        [JsonIgnore] public bool WrongProfile { get; set; } = false;
        [JsonPropertyName("affinda_available")] public bool AffindaAvailable { get; set; }
        [JsonPropertyName("recommendation")] public string Summary { get; set; } = "";
        [JsonPropertyName("not_matched_feedback")] public NotMatchedFeedback? NotMatchedFeedback { get; set; }
        [JsonPropertyName("near_miss_detail")] public NearMissDetail? NearMissDetail { get; set; }
        [JsonPropertyName("error")] public string? Error { get; set; }
    }

    public class BatchApiResponse
    {
        [JsonPropertyName("total")] public int Total { get; set; }
        [JsonPropertyName("matched")] public int Matched { get; set; }
        [JsonPropertyName("not_matched")] public int NotMatched { get; set; }
        [JsonPropertyName("near_misses")] public int NearMisses { get; set; }
        [JsonPropertyName("domain_mismatches")] public int DomainMismatches { get; set; }
        [JsonIgnore] public int WrongProfiles { get; set; } = 0;
        [JsonPropertyName("tier_summary")] public Dictionary<string, int> TierSummary { get; set; } = new();
        [JsonPropertyName("threshold")] public int Threshold { get; set; }
        [JsonPropertyName("results")] public List<ResumeResult> Results { get; set; } = new();
    }

    public class ResumeMatcherInput
    {
        public string JdText { get; set; } = "";
        public int Threshold { get; set; } = 40;
        public List<IFormFile> Resumes { get; set; } = new();
    }

    public class ResumeMatcherViewModel
    {
        public string JdText { get; set; } = "";
        public int Threshold { get; set; } = 40;
        public BatchApiResponse? ApiResult { get; set; }
        public string? ErrorMsg { get; set; }
        public List<DbResume> DbResumes { get; set; } = new();  // ← NEW
    }
}