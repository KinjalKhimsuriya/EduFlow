using Microsoft.AspNetCore.Mvc;
using EduFlow.Database;
using EduFlow.Models;
using Microsoft.EntityFrameworkCore;

namespace EduFlow.Controllers
{
    public class AssignmentsController : Controller
    {
        private readonly EduFlowDB _context;
        private readonly IWebHostEnvironment _environment;

        public AssignmentsController(EduFlowDB context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        private bool IsAdmin()
        {
            return HttpContext.Session.GetString("UserRole") == "Admin";
        }

        public async Task<IActionResult> StudentAssignments()
        {
            var assignments = await _context.Assignments.Include(a => a.Course).ThenInclude(c => c.Standard).ToListAsync();
            return View("../Student/Assignments", assignments);
        }

        public async Task<IActionResult> AdminAssignments()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            ViewBag.Standards = await _context.Standards.ToListAsync();
            var assignments = await _context.Assignments.Include(a => a.Course).ThenInclude(c => c.Standard).ToListAsync();
            return View("../Admin/Assignments", assignments);
        }

        [HttpPost]
        public async Task<IActionResult> Create(AssignmentModel? assignment, IFormFile? attachment)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            if (assignment == null)
            {
                TempData["Error"] = "Form submission failed.";
                return RedirectToAction(nameof(AdminAssignments));
            }

            try
            {
                if (attachment != null && attachment.Length > 0)
                {
                    string uploadsFolder = Path.Combine(_environment.WebRootPath, "assignments");
                    if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                    string uniqueFileName = Guid.NewGuid().ToString() + "_" + attachment.FileName;
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await attachment.CopyToAsync(fileStream);
                    }
                    assignment.FileUrl = "/assignments/" + uniqueFileName;
                }

                assignment.CreatedAt = DateTime.Now;
                _context.Assignments.Add(assignment);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(AdminAssignments));
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error creating assignment: " + ex.Message;
                return RedirectToAction(nameof(AdminAssignments));
            }
        }

        [HttpPost]
        public async Task<IActionResult> Edit(AssignmentModel assignment, IFormFile? attachment)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            try
            {
                var existing = await _context.Assignments.FindAsync(assignment.Id);
                if (existing != null)
                {
                    existing.Title = assignment.Title;
                    existing.Description = assignment.Description;
                    existing.CourseId = assignment.CourseId;
                    existing.MaxScore = assignment.MaxScore;
                    existing.DueDate = assignment.DueDate;

                    if (attachment != null && attachment.Length > 0)
                    {
                        string uploadsFolder = Path.Combine(_environment.WebRootPath, "assignments");
                        if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
                        string uniqueFileName = Guid.NewGuid().ToString() + "_" + attachment.FileName;
                        string filePath = Path.Combine(uploadsFolder, uniqueFileName);
                        using (var fileStream = new FileStream(filePath, FileMode.Create))
                        {
                            await attachment.CopyToAsync(fileStream);
                        }
                        existing.FileUrl = "/assignments/" + uniqueFileName;
                    }
                    await _context.SaveChangesAsync();
                }
                return RedirectToAction(nameof(AdminAssignments));
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error updating assignment: " + ex.Message;
                return RedirectToAction(nameof(AdminAssignments));
            }
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            try
            {
                var assignment = await _context.Assignments.FindAsync(id);
                if (assignment != null)
                {
                    _context.Assignments.Remove(assignment);
                    await _context.SaveChangesAsync();
                }
                return RedirectToAction(nameof(AdminAssignments));
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error deleting assignment: " + ex.Message;
                return RedirectToAction(nameof(AdminAssignments));
            }
        }
    }
}
