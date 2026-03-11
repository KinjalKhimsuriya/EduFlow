using Microsoft.AspNetCore.Mvc;
using EduFlow.Database;
using EduFlow.Models;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace EduFlow.Controllers
{
    public class AdminController : Controller
    {
        private readonly EduFlowDB _context;
        private readonly IWebHostEnvironment _hostEnvironment;
        private readonly IPasswordHasher<UserModel> _passwordHasher;

        public AdminController(EduFlowDB context, IWebHostEnvironment hostEnvironment, IPasswordHasher<UserModel> passwordHasher)
        {
            _context = context;
            _hostEnvironment = hostEnvironment;
            _passwordHasher = passwordHasher;
        }

        private bool IsAdmin()
        {
            return HttpContext.Session.GetString("UserRole") == "Admin";
        }

        public async Task<IActionResult> Dashboard()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            // Stats for Dashboard
            ViewBag.TotalStudents = await _context.Students.CountAsync();
            ViewBag.ActiveBatches = await _context.Standards.CountAsync(); 
            ViewBag.TotalCourses = await _context.Courses.CountAsync();
            ViewBag.StudyMaterials = await _context.Materials.CountAsync();
            
            // Real Revenue Calculation
            var totalRevenue = await _context.Payments
                .Where(p => p.Status == "Completed")
                .SumAsync(p => p.Amount);
            ViewBag.TotalRevenue = totalRevenue.ToString("N0") + "+"; 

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
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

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
            if (!IsAdmin()) return Json(new { success = false, message = "Unauthorized" });

            if (ModelState.IsValid)
            {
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

                    // Create user account for student
                    var user = new UserModel
                    {
                        Username = student.Email.Split('@')[0],
                        Email = student.Email,
                        Role = "Student",
                        IsActive = true
                    };
                    user.PasswordHash = _passwordHasher.HashPassword(user, student.Password ?? "Student123");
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
                    return Json(new { success = true, message = "Student added successfully!" });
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
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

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
            if (!IsAdmin()) return Unauthorized();
            var student = await _context.Students.FindAsync(id);
            if (student == null) return NotFound();
            return Json(student);
        }

        [HttpPost]
        public async Task<IActionResult> EditStudent(StudentModel student, IFormFile? profilePicture)
        {
            if (!IsAdmin()) return Json(new { success = false, message = "Unauthorized" });

            try
            {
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
                        if (!string.IsNullOrEmpty(student.Password))
                        {
                            existing.User.PasswordHash = _passwordHasher.HashPassword(existing.User, student.Password);
                        }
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
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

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
