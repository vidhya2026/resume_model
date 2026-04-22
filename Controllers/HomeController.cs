using Microsoft.AspNetCore.Mvc;
using resume_model.Data;
using resume_model.Models;
using System.Diagnostics;

namespace resume_model.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        
        
        private readonly ApplicationdbContext _context;

        public HomeController(ApplicationdbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var names = _context.InfoTable.ToList();
            return View(names);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
