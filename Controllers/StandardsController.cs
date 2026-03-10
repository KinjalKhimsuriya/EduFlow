using Microsoft.AspNetCore.Mvc;
using EduFlow.Database;
using EduFlow.Models;
using Microsoft.EntityFrameworkCore;

namespace EduFlow.Controllers
{
    public class StandardsController : Controller
    {
        private readonly EduFlowDB _context;

        public StandardsController(EduFlowDB context)
        {
            _context = context;
        }

        private bool IsAdmin()
        {
            return HttpContext.Session.GetString("UserRole") == "Admin";
        }

        public async Task<IActionResult> Index()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            var standards = await _context.Standards.ToListAsync();
            return View("../Admin/Standards", standards);
        }

        [HttpPost]
        public async Task<IActionResult> Create(StandardModel standard)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            if (ModelState.IsValid)
            {
                _context.Standards.Add(standard);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View("../Admin/Standards", await _context.Standards.ToListAsync());
        }

        [HttpPost]
        public async Task<IActionResult> Edit(StandardModel standard)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            if (ModelState.IsValid)
            {
                _context.Standards.Update(standard);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            var standard = await _context.Standards.FindAsync(id);
            if (standard != null)
            {
                _context.Standards.Remove(standard);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> GetSubjects(int standardId)
        {
            var subjects = await _context.Courses
                .Where(c => c.StandardId == standardId)
                .Select(c => new { id = c.Id, name = c.Title })
                .ToListAsync();
            return Json(subjects);
        }

        [HttpPost]
        public async Task<IActionResult> AddSubject(int standardId, string name)
        {
            if (!IsAdmin()) return Json(new { success = false, message = "Unauthorized" });

            if (string.IsNullOrEmpty(name))
                return Json(new { success = false, message = "Subject name is required" });

            var course = new CourseModel
            {
                StandardId = standardId,
                Title = name,
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            _context.Courses.Add(course);
            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }
    }
}
