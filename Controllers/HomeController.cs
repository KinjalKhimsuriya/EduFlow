using System.Diagnostics;
using EduFlow.Models;
using Microsoft.AspNetCore.Mvc;
using EduFlow.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace EduFlow.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly EduFlowDB _context;
        private readonly IPasswordHasher<UserModel> _passwordHasher;

        public HomeController(ILogger<HomeController> logger, EduFlowDB context, IPasswordHasher<UserModel> passwordHasher)
        {
            _logger = logger;
            _context = context;
            _passwordHasher = passwordHasher;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (HttpContext.Session.GetString("UserRole") == "Admin")
            {
                return RedirectToAction("Dashboard", "Admin");
            }
            if (HttpContext.Session.GetString("UserRole") == "Student")
            {
                return RedirectToAction("Dashboard", "Student");
            }
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string username, string password)
        {
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                ViewBag.Error = "Please enter both credentials.";
                return View();
            }

            // 1. Find user by Username or Email (Case-insensitive for most SQL collations)
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username == username || u.Email == username);

            if (user == null)
            {
                ViewBag.Error = "No account found with this username or email.";
                return View();
            }

            // 2. Check password
            var verificationResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
            if (verificationResult == PasswordVerificationResult.Failed)
            {
                ViewBag.Error = "Incorrect password. Please try again.";
                return View();
            }

            // 3. Check if active
            if (!user.IsActive)
            {
                ViewBag.Error = "This account is currently inactive. Please contact your administrator.";
                return View();
            }

            // 4. Set Sessions and Redirect
            HttpContext.Session.SetInt32("UserId", user.Id);
            HttpContext.Session.SetString("Username", user.Username);
            HttpContext.Session.SetString("UserRole", user.Role);

            if (user.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
            {
                var admin = await _context.Admins.FirstOrDefaultAsync(a => a.UserId == user.Id);
                if (admin != null)
                {
                    HttpContext.Session.SetString("ProfilePicture", admin.ProfilePicture ?? "");
                }
                return RedirectToAction("Dashboard", "Admin");
            }
            else if (user.Role.Equals("Student", StringComparison.OrdinalIgnoreCase))
            {
                var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == user.Id);
                if (student != null)
                {
                    HttpContext.Session.SetInt32("StandardId", student.StandardId ?? 0);
                    HttpContext.Session.SetString("ProfilePicture", student.ProfilePicture ?? "");
                }
                return RedirectToAction("Dashboard", "Student");
            }
            
            ViewBag.Error = "User role not recognized.";
            return View();

            ViewBag.Error = "Invalid credentials or access denied.";
            return View();
        }

        [HttpGet]
        public IActionResult Activate()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Activate(string enrollmentNo, string email, string password)
        {
            var student = await _context.Students.Include(s => s.User)
                .FirstOrDefaultAsync(s => s.EnrollmentNumber == enrollmentNo && s.Email == email);

            if (student == null)
            {
                ViewBag.Error = "No student record found with these details. Please contact your coordinator.";
                return View();
            }

            if (student.UserId != null && student.User != null && student.User.IsActive)
            {
                ViewBag.Error = "Portal already activated. Please login instead.";
                return View();
            }

            // Create or update User
            UserModel user;
            if (student.UserId == null)
            {
                user = new UserModel
                {
                    Username = student.Email,
                    Role = "Student",
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };
                user.PasswordHash = _passwordHasher.HashPassword(user, password);
                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                student.UserId = user.Id;
                _context.Update(student);
            }
            else
            {
                user = student.User;
                user.PasswordHash = _passwordHasher.HashPassword(user, password);
                user.IsActive = true;
                _context.Update(user);
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Portal activated successfully! You can now login.";
            return RedirectToAction("Login");
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
