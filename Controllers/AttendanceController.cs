using Microsoft.AspNetCore.Mvc;
using EduFlow.Database;
using EduFlow.Models;
using Microsoft.EntityFrameworkCore;

namespace EduFlow.Controllers
{
    public class AttendanceController : Controller
    {
        private readonly EduFlowDB _context;

        public AttendanceController(EduFlowDB context)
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

            ViewBag.Standards = await _context.Standards.ToListAsync();
            return View("../Admin/Attendance");
        }

        [HttpGet]
        public async Task<IActionResult> GetStudentsByStandard(int standardId, DateTime date)
        {
            if (!IsAdmin()) return Unauthorized();

            var students = await _context.Students
                .Where(s => s.StandardId == standardId && s.Status == "Active")
                .Select(s => new {
                    s.Id,
                    s.FullName,
                    s.EnrollmentNumber,
                    // Check if attendance already marked
                    Status = _context.Attendances
                        .Where(a => a.StudentId == s.Id && a.Date.Date == date.Date)
                        .Select(a => a.Status)
                        .FirstOrDefault() ?? "P" // Default to Present if not marked
                })
                .ToListAsync();

            return Json(students);
        }

        [HttpPost]
        public async Task<IActionResult> MarkAttendance([FromBody] AttendanceSubmission submission)
        {
            if (!IsAdmin()) return Json(new { success = false, message = "Unauthorized" });

            if (submission == null || submission.Records == null || !submission.Records.Any())
            {
                return Json(new { success = false, message = "No records provided" });
            }

            try
            {
                foreach (var record in submission.Records)
                {
                    var existing = await _context.Attendances
                        .FirstOrDefaultAsync(a => a.StudentId == record.StudentId && a.Date.Date == submission.Date.Date);

                    if (existing != null)
                    {
                        existing.Status = record.Status;
                    }
                    else
                    {
                        var attendance = new AttendanceModel
                        {
                            StudentId = record.StudentId,
                            Date = submission.Date,
                            Status = record.Status
                        };
                        _context.Attendances.Add(attendance);
                    }
                }

                await _context.SaveChangesAsync();
                return Json(new { success = true, message = "Attendance marked successfully!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }
    }

    public class AttendanceSubmission
    {
        public DateTime Date { get; set; }
        public List<AttendanceRecord> Records { get; set; }
    }

    public class AttendanceRecord
    {
        public int StudentId { get; set; }
        public string Status { get; set; }
    }
}
