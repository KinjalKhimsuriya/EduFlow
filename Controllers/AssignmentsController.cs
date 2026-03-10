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

        public async Task<IActionResult> ManageSubmissions(int assignmentId)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            var assignment = await _context.Assignments.Include(a => a.Course).FirstOrDefaultAsync(a => a.Id == assignmentId);
            if (assignment == null) return NotFound();

            var submissions = await _context.Submissions
                .Include(s => s.Student)
                .Where(s => s.AssignmentId == assignmentId)
                .OrderByDescending(s => s.SubmittedAt)
                .ToListAsync();

            ViewBag.AssignmentTitle = assignment.Title;
            ViewBag.AssignmentId = assignmentId;
            ViewBag.MaxScore = assignment.MaxScore;
            ViewBag.Subject = assignment.Course?.Title;

            return View("../Admin/Submissions", submissions);
        }

        [HttpPost]
        public async Task<IActionResult> GradeSubmission(int id, decimal score, string feedback)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            try
            {
                var submission = await _context.Submissions.FindAsync(id);
                if (submission != null)
                {
                    submission.Score = score;
                    submission.Feedback = feedback;
                    submission.IsGraded = true;
                    
                    // Simple grade calculation
                    var assignment = await _context.Assignments.FindAsync(submission.AssignmentId);
                    if (assignment != null && assignment.MaxScore > 0)
                    {
                        double pct = (double)score / (double)assignment.MaxScore * 100;
                        submission.Grade = pct >= 90 ? "A+" : pct >= 80 ? "A" : pct >= 70 ? "B" : pct >= 60 ? "C" : pct >= 50 ? "D" : "F";
                    }

                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Submission graded successfully!";
                }
                return RedirectToAction("ManageSubmissions", new { assignmentId = submission?.AssignmentId });
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error grading submission: " + ex.Message;
                return RedirectToAction(nameof(AdminAssignments));
            }
        }
    }
}
