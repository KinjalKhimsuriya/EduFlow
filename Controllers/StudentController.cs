using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using EduFlow.Models;
using EduFlow.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using EduFlow.Filters;

namespace EduFlow.Controllers
{
    [EduFlowAuthorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly EduFlowDB _context;
        private readonly IPasswordHasher<UserModel> _passwordHasher;

        public StudentController(EduFlowDB context, IPasswordHasher<UserModel> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        public IActionResult Index()
        {
            return RedirectToAction("Dashboard");
        }

        public async Task<IActionResult> Dashboard()
        {

            int? studentUserId = HttpContext.Session.GetInt32("UserId");
            var student = await _context.Students.Include(s => s.Standard).FirstOrDefaultAsync(s => s.UserId == studentUserId);
            if (student == null) return RedirectToAction("Login", "Home");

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

        public async Task<IActionResult> Notifications()
        {
            int? studentUserId = HttpContext.Session.GetInt32("UserId");
            var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == studentUserId);
            if (student == null) return RedirectToAction("Login", "Home");

            var notifications = await _context.Notifications
                .Where(n => n.StandardId == 0 || n.StandardId == student.StandardId)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            bool needsUpdate = false;
            foreach (var n in notifications.Where(x => !x.IsRead))
            {
                n.IsRead = true;
                needsUpdate = true;
            }

            if (needsUpdate)
            {
                await _context.SaveChangesAsync();
            }

            return View(notifications);
        }

        public async Task<IActionResult> Materials()
        {
            int? studentUserId = HttpContext.Session.GetInt32("UserId");
            var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == studentUserId);
            if (student == null) return RedirectToAction("Login", "Home");

            var materials = await _context.Materials.Where(m => m.StandardId == student.StandardId)
                .OrderByDescending(m => m.CreatedAt).ToListAsync();
            return View(materials);
        }

        public async Task<IActionResult> Assignments()
        {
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
            int? studentUserId = HttpContext.Session.GetInt32("UserId");
            var student = await _context.Students.Include(s => s.Standard).FirstOrDefaultAsync(s => s.UserId == studentUserId);
            if (student == null) return RedirectToAction("Login", "Home");

            // Calculate Total Fees (Sum of Course Prices for this Standard)
            var totalPayable = await _context.Courses
                .Where(c => c.StandardId == student.StandardId)
                .SumAsync(c => c.Price);

            var payments = await _context.Payments
                .Where(p => p.StudentId == student.Id)
                .OrderByDescending(p => p.PaymentDate).ToListAsync();

            var totalPaid = payments.Sum(p => p.Amount);
            
            ViewBag.TotalPayable = totalPayable;
            ViewBag.TotalPaid = totalPaid;
            ViewBag.Balance = totalPayable - totalPaid;

            return View(payments);
        }

        public async Task<IActionResult> Profile()
        {
            int? studentUserId = HttpContext.Session.GetInt32("UserId");
            var student = await _context.Students.Include(s => s.Standard).FirstOrDefaultAsync(s => s.UserId == studentUserId);
            if (student == null) return RedirectToAction("Login", "Home");
            return View(student);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateProfile(StudentModel model, IFormFile? ProfilePic)
        {
            int? studentUserId = HttpContext.Session.GetInt32("UserId");
            var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == studentUserId);
            
            if (student != null)
            {
                student.FullName = model.FullName;
                student.MobileNumber = model.MobileNumber;
                student.Gender = model.Gender;

                if (ProfilePic != null && ProfilePic.Length > 0)
                {
                    try
                    {
                        string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "students");
                        if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                        string uniqueFileName = Guid.NewGuid().ToString() + "_" + ProfilePic.FileName;
                        string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        // Delete old picture if exists
                        if (!string.IsNullOrEmpty(student.ProfilePicture))
                        {
                            string oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", student.ProfilePicture.TrimStart('/'));
                            if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
                        }

                        using (var fileStream = new FileStream(filePath, FileMode.Create))
                        {
                            await ProfilePic.CopyToAsync(fileStream);
                        }

                        student.ProfilePicture = "/uploads/students/" + uniqueFileName;
                        HttpContext.Session.SetString("ProfilePicture", student.ProfilePicture);
                    }
                    catch (Exception ex)
                    {
                        TempData["Error"] = "Error uploading profile picture: " + ex.Message;
                    }
                }
                
                // Update Name in session
                HttpContext.Session.SetString("FullName", student.FullName);

                await _context.SaveChangesAsync();
                TempData["Success"] = "Profile updated successfully!";
            }
            return RedirectToAction("Profile");
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            if (newPassword != confirmPassword)
            {
                TempData["PasswordError"] = "New passwords do not match.";
                return RedirectToAction("Profile");
            }

            int? userId = HttpContext.Session.GetInt32("UserId");
            var user = await _context.Users.FindAsync(userId);
            
            if (user != null)
            {
                var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, currentPassword);
                if (result == PasswordVerificationResult.Success)
                {
                    user.PasswordHash = _passwordHasher.HashPassword(user, newPassword);
                    await _context.SaveChangesAsync();
                    TempData["PasswordSuccess"] = "Password changed successfully!";
                }
                else
                {
                    TempData["PasswordError"] = "Incorrect current password.";
                }
            }
            return RedirectToAction("Profile");
        }

        [HttpPost]
        public async Task<IActionResult> SubmitAssignment(int assignmentId, IFormFile submissionFile)
        {
            int? studentUserId = HttpContext.Session.GetInt32("UserId");
            var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == studentUserId);
            if (student == null) return RedirectToAction("Login", "Home");

            if (submissionFile != null && submissionFile.Length > 0)
            {
                try
                {
                    // Basic file validation
                    var allowedExtensions = new[] { ".pdf", ".docx", ".jpg", ".png", ".zip" };
                    var extension = Path.GetExtension(submissionFile.FileName).ToLower();
                    if (!allowedExtensions.Contains(extension))
                    {
                        TempData["Error"] = "Invalid file type. Allowed: " + string.Join(", ", allowedExtensions);
                        return RedirectToAction("Assignments");
                    }

                    if (submissionFile.Length > 5 * 1024 * 1024) // 5MB limit
                    {
                        TempData["Error"] = "File size exceeds the 5MB limit.";
                        return RedirectToAction("Assignments");
                    }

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

        [HttpPost]
        public async Task<IActionResult> DeleteSubmission(int id)
        {
            int? studentUserId = HttpContext.Session.GetInt32("UserId");
            var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == studentUserId);
            if (student == null) return RedirectToAction("Login", "Home");

            var submission = await _context.Submissions.FindAsync(id);
            if (submission != null && submission.StudentId == student.Id)
            {
                if (submission.IsGraded)
                {
                    TempData["Error"] = "Cannot delete a submission that has already been graded.";
                }
                else
                {
                    // Delete physical file
                    string filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", submission.FileUrl.TrimStart('/'));
                    if (System.IO.File.Exists(filePath)) System.IO.File.Delete(filePath);

                    _context.Submissions.Remove(submission);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Submission deleted successfully.";
                }
            }
            return RedirectToAction("Submissions");
        }

        public async Task<IActionResult> Submissions()
        {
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
        public async Task<IActionResult> Progress()
        {
            int? studentUserId = HttpContext.Session.GetInt32("UserId");
            var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == studentUserId);
            if (student == null) return RedirectToAction("Login", "Home");

            // Results
            var results = await _context.Results.Include(r => r.Exam).ThenInclude(e => e.Course)
                .Where(r => r.StudentId == student.Id)
                .OrderByDescending(r => r.ResultDate).ToListAsync();

            // Stats
            var totalExamsCount = await _context.Exams.CountAsync(e => e.Date <= DateTime.Now && _context.Courses.Any(c => c.Id == e.CourseId && c.StandardId == student.StandardId));
            ViewBag.TotalExamsCount = totalExamsCount;
            ViewBag.GradedCount = results.Count;
            ViewBag.PendingCount = Math.Max(0, totalExamsCount - results.Count);

            int totalPct = 0;
            if (results.Any())
            {
                foreach (var r in results)
                {
                    if (r.Exam != null && r.Exam.MaxMarks > 0)
                        totalPct += (int)((double)r.MarksObtained / r.Exam.MaxMarks * 100);
                }
                ViewBag.AvgScore = totalPct / results.Count;
            }
            else
            {
                ViewBag.AvgScore = 0;
            }

            // Chart Data (Chronological order)
            var chartResults = results.OrderBy(r => r.ResultDate).ToList();
            ViewBag.ChartLabels = chartResults.Select(r => r.Exam?.Title ?? "Exam").ToList();
            ViewBag.ChartData = chartResults.Select(r => (r.Exam != null && r.Exam.MaxMarks > 0) ? (int)((double)r.MarksObtained / r.Exam.MaxMarks * 100) : 0).ToList();

            // Attendance (Recent 5)
            ViewBag.RecentAttendance = await _context.Attendances.Where(a => a.StudentId == student.Id)
                .OrderByDescending(a => a.Date).Take(5).ToListAsync();

            return View(results);
        }
    }
}
