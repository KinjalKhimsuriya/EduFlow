using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using EduFlow.Models;
using EduFlow.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using EduFlow.Filters;
using EduFlow.Services;

namespace EduFlow.Controllers
{
    [EduFlowAuthorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly EduFlowDB _context;
        private readonly IWebHostEnvironment _hostEnvironment;
        private readonly IPasswordHasher<UserModel> _passwordHasher;
        private readonly IEmailService _emailService;

        public AdminController(EduFlowDB context, IWebHostEnvironment hostEnvironment, IPasswordHasher<UserModel> passwordHasher, IEmailService emailService)
        {
            _context = context;
            _hostEnvironment = hostEnvironment;
            _passwordHasher = passwordHasher;
            _emailService = emailService;
        }

        public async Task<IActionResult> Dashboard()
        {

            // Stats for Dashboard
            ViewBag.TotalStudents = await _context.Students.CountAsync();
            ViewBag.ActiveBatches = await _context.Standards.CountAsync(); 
            ViewBag.TotalCourses = await _context.Courses.CountAsync();
            ViewBag.StudyMaterials = await _context.Materials.CountAsync();
            
            // Real Revenue Calculation
            var totalRevenue = await _context.Payments
                .Where(p => p.Status == "Completed")
                .SumAsync(p => p.Amount);
            ViewBag.TotalRevenue = totalRevenue.ToString("N0"); 

            // Dynamic Stats for Cards
            ViewBag.UpcomingExams = await _context.Exams.CountAsync(e => e.Date >= DateTime.Now);
            ViewBag.ActiveAssignments = await _context.Assignments.CountAsync(a => a.DueDate >= DateTime.Now);

            // Data for Charts
            var standardStats = await _context.Standards
                .Select(s => new { 
                    Name = s.Name, 
                    Count = s.Students.Count() 
                }).ToListAsync();

            ViewBag.ChartLabels = standardStats.Select(s => s.Name).ToList();
            ViewBag.ChartData = standardStats.Select(s => s.Count).ToList();

            // Recent Registrations
            var recentStudents = await _context.Students
                .Include(s => s.Standard)
                .OrderByDescending(s => s.CreatedAt)
                .Take(5)
                .ToListAsync();

            return View(recentStudents);
        }

        public async Task<IActionResult> Students(int? standardId, string? status, string? search)
        {

            var query = _context.Students.Include(s => s.Standard).AsQueryable();

            if (standardId.HasValue)
                query = query.Where(s => s.StandardId == standardId.Value);

            if (!string.IsNullOrEmpty(status))
                query = query.Where(s => s.Status == status);

            if (!string.IsNullOrEmpty(search))
                query = query.Where(s => s.FullName.Contains(search) || s.Email.Contains(search));

            var students = await query.OrderByDescending(s => s.CreatedAt).ToListAsync();
            
            ViewBag.Standards = await _context.Standards.ToListAsync();
            return View(students);
        }

        [HttpPost]
        public async Task<IActionResult> AddStudent(StudentModel student, IFormFile? profilePicture)
        {

            if (ModelState.IsValid)
            {
                var isDuplicate = await _context.Students.AnyAsync(s => s.Email == student.Email || s.MobileNumber == student.MobileNumber);
                if (isDuplicate)
                {
                    return Json(new { success = false, message = "Student already exists" });
                }

                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    // Handle Profile Picture Upload
                    if (profilePicture != null)
                    {
                        // Ensure uploads folder exists
                        string uploadsFolder = Path.Combine(_hostEnvironment.WebRootPath, "uploads", "students");
                        if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
                        
                        string uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(profilePicture.FileName);
                        string filePath = Path.Combine(uploadsFolder, uniqueFileName);
                        using (var fileStream = new FileStream(filePath, FileMode.Create))
                        {
                            await profilePicture.CopyToAsync(fileStream);
                        }
                        student.ProfilePicture = "/uploads/students/" + uniqueFileName;
                    }

                    // Create user account for student with secure token
                    var token = Guid.NewGuid().ToString("N");
                    var user = new UserModel
                    {
                        Username = student.Email.Split('@')[0],
                        Email = student.Email,
                        Role = "Student",
                        IsActive = true,
                        ResetToken = token,
                        ResetTokenExpiry = DateTime.Now.AddHours(24)
                    };
                    user.PasswordHash = _passwordHasher.HashPassword(user, Guid.NewGuid().ToString());
                    _context.Users.Add(user);
                    await _context.SaveChangesAsync();

                    student.UserId = user.Id;
                    student.Status = "Active";
                    student.EnrollmentNumber = "TEMP"; 
                    _context.Students.Add(student);
                    await _context.SaveChangesAsync();

                    // Generate real enrollment number
                    student.EnrollmentNumber = $"EDU-{DateTime.Now.Year}-{student.Id!.Value:D4}";
                    await _context.SaveChangesAsync();

                    await transaction.CommitAsync();

                    // Send Setup Email
                    string setPasswordLink = $"{this.Request.Scheme}://{this.Request.Host}/Home/SetPassword?token={token}";
                    string emailBody = $@"
                        <h3>Welcome to EduFlow!</h3>
                        <p>Dear {student.FullName},</p>
                        <p>Your registration is successful. Your Enrollment Number is: <strong>{student.EnrollmentNumber}</strong></p>
                        <p>Please click the link below to set up your password and access your portal:</p>
                        <p><a href='{setPasswordLink}'>Set Password</a></p>
                        <p>This link will expire in 24 hours.</p>";
                    
                    try 
                    {
                        await _emailService.SendEmailAsync(student.Email, "EduFlow - Set Your Password", emailBody);
                        return Json(new { success = true, message = "Student added successfully!" });
                    }
                    catch (Exception emailEx)
                    {
                        return Json(new { success = true, message = $"Student added successfully, but failed to send email. Error: {emailEx.Message}" });
                    }
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return Json(new { success = false, message = $"Database error: {ex.InnerException?.Message ?? ex.Message}" });
                }
            }

            var errors = ModelState.Where(ms => ms.Value!.Errors.Any())
                                   .Select(ms => new { 
                                       Field = ms.Key, 
                                       Message = ms.Value!.Errors.First().ErrorMessage 
                                   })
                                   .ToList();
            
            return Json(new { success = false, message = "Validation failed", errors = errors });
        }

        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id)
        {

            var student = await _context.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
            if (student != null)
            {
                student.Status = (student.Status == "Active") ? "Inactive" : "Active";
                if (student.User != null)
                {
                    student.User.IsActive = (student.Status == "Active");
                }
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Students");
        }

        [HttpGet]
        public async Task<IActionResult> GetStudent(int id)
        {
            var student = await _context.Students.FindAsync(id);
            if (student == null) return NotFound();
            return Json(student);
        }

        [HttpPost]
        public async Task<IActionResult> EditStudent(StudentModel student, IFormFile? profilePicture)
        {

            try
            {
                var isDuplicate = await _context.Students.AnyAsync(s => (s.Email == student.Email || s.MobileNumber == student.MobileNumber) && s.Id != student.Id);
                if (isDuplicate)
                {
                    return Json(new { success = false, message = "Another student already uses this Email or Mobile Number" });
                }

                var existing = await _context.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == student.Id);
                if (existing != null)
                {
                    // Handle Profile Picture Update
                    if (profilePicture != null)
                    {
                        string uploadsFolder = Path.Combine(_hostEnvironment.WebRootPath, "uploads", "students");
                        if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
                        
                        string uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(profilePicture.FileName);
                        string filePath = Path.Combine(uploadsFolder, uniqueFileName);
                        using (var fileStream = new FileStream(filePath, FileMode.Create))
                        {
                            await profilePicture.CopyToAsync(fileStream);
                        }
                        
                        // Delete old file if exists
                        if (!string.IsNullOrEmpty(existing.ProfilePicture))
                        {
                            string oldPath = Path.Combine(_hostEnvironment.WebRootPath, existing.ProfilePicture.TrimStart('/'));
                            if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
                        }

                        existing.ProfilePicture = "/uploads/students/" + uniqueFileName;
                    }

                    existing.FullName = student.FullName;
                    existing.Email = student.Email;
                    existing.MobileNumber = student.MobileNumber;
                    existing.StandardId = student.StandardId;
                    existing.Gender = student.Gender;
                    existing.Address = student.Address;

                    if (existing.User != null)
                    {
                        existing.User.Email = student.Email;
                        existing.User.Username = student.Email.Split('@')[0];
                    }

                    await _context.SaveChangesAsync();
                    return Json(new { success = true, message = "Student updated successfully!" });
                }
                return Json(new { success = false, message = "Student not found" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Update failed: {ex.InnerException?.Message ?? ex.Message}" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> DeleteStudent(int id)
        {

            var student = await _context.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
            if (student != null)
            {
                student.Status = "Inactive"; // Soft delete
                if (student.User != null)
                {
                    student.User.IsActive = false;
                }
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Students");
        }
    }
}
