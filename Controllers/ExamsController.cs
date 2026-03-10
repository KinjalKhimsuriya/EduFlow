using Microsoft.AspNetCore.Mvc;
using EduFlow.Database;
using EduFlow.Models;
using Microsoft.EntityFrameworkCore;

namespace EduFlow.Controllers
{
    public class ExamsController : Controller
    {
        private readonly EduFlowDB _context;

        public ExamsController(EduFlowDB context)
        {
            _context = context;
        }

        private bool IsAdmin()
        {
            return HttpContext.Session.GetString("UserRole") == "Admin";
        }

        public async Task<IActionResult> AdminExams()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            ViewBag.Standards = await _context.Standards.ToListAsync();
            var exams = await _context.Exams.Include(e => e.Course).ThenInclude(c => c.Standard).ToListAsync();
            return View("../Admin/Exams", exams);
        }

        [HttpPost]
        public async Task<IActionResult> Create(ExamModel? exam)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            if (exam == null)
            {
                TempData["Error"] = "Form submission failed. Missing data.";
                return RedirectToAction(nameof(AdminExams));
            }

            try
            {
                _context.Exams.Add(exam);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(AdminExams));
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error creating exam: " + ex.Message;
                return RedirectToAction(nameof(AdminExams));
            }
        }

        [HttpPost]
        public async Task<IActionResult> Edit(ExamModel exam)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            try
            {
                var existing = await _context.Exams.FindAsync(exam.Id);
                if (existing != null)
                {
                    existing.Title = exam.Title;
                    existing.CourseId = exam.CourseId;
                    existing.Date = exam.Date;
                    existing.MaxMarks = exam.MaxMarks;
                    existing.ExamType = exam.ExamType;
                    await _context.SaveChangesAsync();
                }
                return RedirectToAction(nameof(AdminExams));
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error updating exam: " + ex.Message;
                return RedirectToAction(nameof(AdminExams));
            }
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            try
            {
                var exam = await _context.Exams.FindAsync(id);
                if (exam != null)
                {
                    _context.Exams.Remove(exam);
                    await _context.SaveChangesAsync();
                }
                return RedirectToAction(nameof(AdminExams));
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error deleting exam: " + ex.Message;
                return RedirectToAction(nameof(AdminExams));
            }
        }
    }
}
