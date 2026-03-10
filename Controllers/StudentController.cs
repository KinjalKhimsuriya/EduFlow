using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using EduFlow.Database;
using EduFlow.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace EduFlow.Controllers
{
    public class StudentController : Controller
    {
        private readonly EduFlowDB _context;

        public StudentController(EduFlowDB context)
        {
            _context = context;
        }

        private bool IsStudent()
        {
            return HttpContext.Session.GetString("UserRole") == "Student";
        }

        public IActionResult Index()
        {
            return RedirectToAction("Dashboard");
        }

        public async Task<IActionResult> Dashboard()
        {
            if (!IsStudent()) return RedirectToAction("Login", "Home");

            int? studentUserId = HttpContext.Session.GetInt32("UserId");
            var student = await _context.Students.Include(s => s.Standard).FirstOrDefaultAsync(s => s.UserId == studentUserId);
            if (student == null) return RedirectToAction("Login", "Home");

            ViewBag.StudentName = student.FullName;
            ViewBag.StandardName = student.Standard?.Name ?? "N/A";

            // Stats
            var subjects = await _context.Courses.Where(c => c.StandardId == student.StandardId).ToListAsync();
            ViewBag.TotalSubjects = subjects.Count;
            ViewBag.TotalMaterials = await _context.Materials.CountAsync(m => m.StandardId == student.StandardId);
            ViewBag.TotalAssignments = await _context.Assignments.Include(a => a.Course).CountAsync(a => a.Course.StandardId == student.StandardId);
            
            var attendanceList = await _context.Attendances.Where(a => a.StudentId == student.Id).ToListAsync();
            ViewBag.AttendancePercentage = attendanceList.Count > 0 
                ? (int)((double)attendanceList.Count(a => a.Status == "P") / attendanceList.Count * 100) 
                : 100;

            // Pending Assignments (Assignments without a submission)
            var submissionIds = await _context.Submissions.Where(s => s.StudentId == student.Id).Select(s => s.AssignmentId).ToListAsync();
            var pendingAssignments = await _context.Assignments.Include(a => a.Course)
                .Where(a => a.Course.StandardId == student.StandardId && !submissionIds.Contains(a.Id ?? 0))
                .OrderBy(a => a.DueDate).Take(3).ToListAsync();
            ViewBag.PendingAssignments = pendingAssignments;
            ViewBag.PendingCount = pendingAssignments.Count;

            // Recent Results
            var recentResults = await _context.Results.Include(r => r.Exam).ThenInclude(e => e.Course)
                .Where(r => r.StudentId == student.Id)
                .OrderByDescending(r => r.ResultDate).Take(3).ToListAsync();
            ViewBag.RecentResults = recentResults;

            // Overall Grade Calculation
            var allResults = await _context.Results.Where(r => r.StudentId == student.Id).ToListAsync();
            int totalPct = 0;
            string grade = "N/A";
            if (allResults.Any())
            {
                foreach (var r in allResults)
                {
                    var exam = await _context.Exams.FindAsync(r.ExamId);
                    if (exam != null && exam.MaxMarks > 0)
                        totalPct += (int)((double)r.MarksObtained / exam.MaxMarks * 100);
                }
                int avgPct = totalPct / allResults.Count;
                ViewBag.AvgPercentage = avgPct;
                grade = avgPct >= 90 ? "A+" : avgPct >= 80 ? "A" : avgPct >= 70 ? "B" : avgPct >= 60 ? "C" : avgPct >= 50 ? "D" : "F";
            }
            else
            {
                ViewBag.AvgPercentage = 0;
            }
            ViewBag.OverallGrade = grade;

            // Fees
            ViewBag.TotalFeesPaid = await _context.Payments.Where(p => p.StudentId == student.Id).SumAsync(p => p.Amount);

            // Recent Items
            ViewBag.RecentMaterials = await _context.Materials.Where(m => m.StandardId == student.StandardId)
                .OrderByDescending(m => m.CreatedAt).Take(3).ToListAsync();
            
            ViewBag.RecentAssignmentsOrdered = await _context.Assignments.Include(a => a.Course).Where(a => a.Course.StandardId == student.StandardId)
                .OrderByDescending(a => a.CreatedAt).Take(3).ToListAsync();

            // Recent Notifications
            ViewBag.RecentNotifications = await _context.Notifications
                .Where(n => n.StandardId == 0 || n.StandardId == student.StandardId)
                .OrderByDescending(n => n.CreatedAt).Take(3).ToListAsync();

            return View();
        }

        public async Task<IActionResult> Materials()
        {
            if (!IsStudent()) return RedirectToAction("Login", "Home");
            int? studentUserId = HttpContext.Session.GetInt32("UserId");
            var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == studentUserId);
            if (student == null) return RedirectToAction("Login", "Home");

            var materials = await _context.Materials.Where(m => m.StandardId == student.StandardId)
                .OrderByDescending(m => m.CreatedAt).ToListAsync();
            return View(materials);
        }

        public async Task<IActionResult> Assignments()
        {
            if (!IsStudent()) return RedirectToAction("Login", "Home");
            int? studentUserId = HttpContext.Session.GetInt32("UserId");
            var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == studentUserId);
            if (student == null) return RedirectToAction("Login", "Home");

            var assignments = await _context.Assignments.Include(a => a.Course)
                .Where(a => a.Course.StandardId == student.StandardId)
                .OrderByDescending(a => a.CreatedAt).ToListAsync();
            return View(assignments);
        }

        public async Task<IActionResult> Attendance()
        {
            if (!IsStudent()) return RedirectToAction("Login", "Home");
            int? studentUserId = HttpContext.Session.GetInt32("UserId");
            var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == studentUserId);
            if (student == null) return RedirectToAction("Login", "Home");

            var attendance = await _context.Attendances.Where(a => a.StudentId == student.Id)
                .OrderByDescending(a => a.Date).ToListAsync();
            
            // Calculate summary
            ViewBag.TotalPresent = attendance.Count(a => a.Status == "P");
            ViewBag.TotalAbsent = attendance.Count(a => a.Status == "A");
            ViewBag.TotalLate = attendance.Count(a => a.Status == "L");
            ViewBag.Percentage = attendance.Count > 0 ? (int)((double)ViewBag.TotalPresent / attendance.Count * 100) : 100;

            return View(attendance);
        }

        public async Task<IActionResult> Results()
        {
            if (!IsStudent()) return RedirectToAction("Login", "Home");
            int? studentUserId = HttpContext.Session.GetInt32("UserId");
            var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == studentUserId);
            if (student == null) return RedirectToAction("Login", "Home");

            var results = await _context.Results.Include(r => r.Exam).ThenInclude(e => e.Course)
                .Where(r => r.StudentId == student.Id)
                .OrderByDescending(r => r.ResultDate).ToListAsync();
            return View(results);
        }

        public async Task<IActionResult> Fees()
        {
            if (!IsStudent()) return RedirectToAction("Login", "Home");
            int? studentUserId = HttpContext.Session.GetInt32("UserId");
            var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == studentUserId);
            if (student == null) return RedirectToAction("Login", "Home");

            var payments = await _context.Payments
                .Where(p => p.StudentId == student.Id)
                .OrderByDescending(p => p.PaymentDate).ToListAsync();

            ViewBag.TotalPaid = payments.Sum(p => p.Amount);
            return View(payments);
        }

        public async Task<IActionResult> Profile()
        {
            if (!IsStudent()) return RedirectToAction("Login", "Home");
            int? studentUserId = HttpContext.Session.GetInt32("UserId");
            var student = await _context.Students.Include(s => s.Standard).FirstOrDefaultAsync(s => s.UserId == studentUserId);
            return View(student);
        }

        [HttpPost]
        public async Task<IActionResult> SubmitAssignment(int assignmentId, IFormFile submissionFile)
        {
            if (!IsStudent()) return RedirectToAction("Login", "Home");
            int? studentUserId = HttpContext.Session.GetInt32("UserId");
            var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == studentUserId);
            if (student == null) return RedirectToAction("Login", "Home");

            if (submissionFile != null && submissionFile.Length > 0)
            {
                try
                {
                    string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "submissions");
                    if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                    string uniqueFileName = Guid.NewGuid().ToString() + "_" + submissionFile.FileName;
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await submissionFile.CopyToAsync(fileStream);
                    }

                    var submission = new SubmissionModel
                    {
                        AssignmentId = assignmentId,
                        StudentId = student.Id ?? 0,
                        FileUrl = "/uploads/submissions/" + uniqueFileName,
                        SubmittedAt = DateTime.Now
                    };

                    _context.Submissions.Add(submission);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Assignment submitted successfully!";
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "Error uploading file: " + ex.Message;
                }
            }
            else
            {
                TempData["Error"] = "Please select a file to submit.";
            }

            return RedirectToAction("Assignments");
        }

        public async Task<IActionResult> Submissions()
        {
            if (!IsStudent()) return RedirectToAction("Login", "Home");
            int? studentUserId = HttpContext.Session.GetInt32("UserId");
            var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == studentUserId);
            if (student == null) return RedirectToAction("Login", "Home");

            var submissions = await _context.Submissions
                .Include(s => s.Assignment)
                .ThenInclude(a => a.Course)
                .Where(s => s.StudentId == student.Id)
                .OrderByDescending(s => s.SubmittedAt)
                .ToListAsync();

            return View(submissions);
        }
    }
}
