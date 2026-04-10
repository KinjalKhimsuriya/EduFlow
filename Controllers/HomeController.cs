using System.Diagnostics;
using EduFlow.Models;
using Microsoft.AspNetCore.Mvc;
using EduFlow.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using EduFlow.Services;

namespace EduFlow.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly EduFlowDB _context;
        private readonly IPasswordHasher<UserModel> _passwordHasher;
        private readonly IEmailService _emailService;

        public HomeController(ILogger<HomeController> logger, EduFlowDB context, IPasswordHasher<UserModel> passwordHasher, IEmailService emailService)
        {
            _logger = logger;
            _context = context;
            _passwordHasher = passwordHasher;
            _emailService = emailService;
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
        public async Task<IActionResult> Login(string username, string password, string loginType = null)
        {
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                ViewBag.Error = "Please enter both credentials.";
                return View();
            }

            UserModel user = null;

            if (loginType == "student")
            {
                if (username.Contains("@"))
                {
                    var student = await _context.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.Email == username);
                    if (student != null) user = student.User;
                }
                else
                {
                    var student = await _context.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.EnrollmentNumber == username);
                    if (student != null) user = student.User;
                }
            }
            else
            {
                // Original logic for Admin
                user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Username == username || u.Email == username);

                if (user == null)
                {
                    var student = await _context.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.EnrollmentNumber == username);
                    if (student != null && student.User != null)
                    {
                        user = student.User;
                    }
                }
            }

            if (user == null)
            {
                ViewBag.Error = "No account found with this username, email, or enrollment number.";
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

            //ViewBag.Error = "Invalid credentials or access denied.";
            //return View();
        }


        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        [HttpGet]
        public async Task<IActionResult> SetPassword(string token)
        {
            if (string.IsNullOrEmpty(token))
            {
                TempData["Error"] = "Invalid token.";
                return RedirectToAction("Login");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.ResetToken == token && u.ResetTokenExpiry > DateTime.Now);
            if (user == null)
            {
                TempData["Error"] = "The password setup link is invalid or has expired.";
                return RedirectToAction("Login");
            }

            ViewBag.Token = token;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SetPassword(string token, string password, string confirmPassword)
        {
            if (password != confirmPassword)
            {
                ViewBag.Error = "Passwords do not match.";
                ViewBag.Token = token;
                return View();
            }

            if (string.IsNullOrEmpty(password) || password.Length < 6)
            {
                ViewBag.Error = "Password must be at least 6 characters long.";
                ViewBag.Token = token;
                return View();
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.ResetToken == token && u.ResetTokenExpiry > DateTime.Now);
            if (user == null)
            {
                TempData["Error"] = "The password setup link is invalid or has expired.";
                return RedirectToAction("Login");
            }

            user.PasswordHash = _passwordHasher.HashPassword(user, password);
            user.ResetToken = null;
            user.ResetTokenExpiry = null;
            user.IsActive = true;

            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Password set successfully! You can now log in.";
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ForgotPassword(string username)
        {
            if (string.IsNullOrEmpty(username))
            {
                ViewBag.Error = "Please enter an email or enrollment number.";
                return View();
            }

            username = username.Trim().ToLower();

            StudentModel? student = null;
            UserModel user = null;

            if (username.Contains("@"))
            {
                student = await _context.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.Email.ToLower() == username);
                if (student != null) user = student.User;
            }
            else
            {
                student = await _context.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.EnrollmentNumber.ToLower() == username);
                if (student != null) user = student.User;
            }

            if (user != null && student != null)
            {
                var token = Guid.NewGuid().ToString("N");
                user.ResetToken = token;
                user.ResetTokenExpiry = DateTime.Now.AddMinutes(30);
                
                _context.Users.Update(user);
                await _context.SaveChangesAsync();

                string resetLink = $"{this.Request.Scheme}://{this.Request.Host}/Home/ResetPassword?token={token}";
                string emailBody = $@"
                    <h3>Password Reset Request</h3>
                    <p>Dear {student.FullName},</p>
                    <p>We received a request to reset the password for your EduFlow portal.</p>
                    <p>Please click the link below to securely reset your password:</p>
                    <p><a href='{resetLink}'>Reset Password</a></p>
                    <p>This link will expire in 30 minutes.</p>
                    <p>If you did not request this, please ignore this email.</p>";

                try 
                {
                    await _emailService.SendEmailAsync(student.Email, "EduFlow - Reset Your Password", emailBody);
                }
                catch (Exception ex)
                {
                    ViewBag.Error = "Email System Failure: " + ex.Message; 
                    return View(); 
                }
            }
            else
            {
                ViewBag.Error = $"Debug info: UserFound={user != null}, StudentFound={student != null}"; 
                return View();
            }

            TempData["Success"] = "If those details are connected to an account, we've sent a reset email.";
            return RedirectToAction("Login");
        }

        [HttpGet]
        public async Task<IActionResult> ResetPassword(string token)
        {
            if (string.IsNullOrEmpty(token))
            {
                TempData["Error"] = "Invalid token.";
                return RedirectToAction("Login");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.ResetToken == token && u.ResetTokenExpiry > DateTime.Now);
            if (user == null)
            {
                TempData["Error"] = "The password reset link is invalid or has expired.";
                return RedirectToAction("Login");
            }

            ViewBag.Token = token;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ResetPassword(string token, string password, string confirmPassword)
        {
            if (password != confirmPassword)
            {
                ViewBag.Error = "Passwords do not match.";
                ViewBag.Token = token;
                return View();
            }

            if (string.IsNullOrEmpty(password) || password.Length < 6)
            {
                ViewBag.Error = "Password must be at least 6 characters long.";
                ViewBag.Token = token;
                return View();
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.ResetToken == token && u.ResetTokenExpiry > DateTime.Now);
            if (user == null)
            {
                TempData["Error"] = "The password reset link is invalid or has expired.";
                return RedirectToAction("Login");
            }

            user.PasswordHash = _passwordHasher.HashPassword(user, password);
            user.ResetToken = null;
            user.ResetTokenExpiry = null;
            user.IsActive = true;

            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Password reset successfully! You can now log in.";
            return RedirectToAction("Login");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
