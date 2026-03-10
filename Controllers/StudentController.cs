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

        public async Task<IActionResult> Dashboard()
        {
            if (!IsStudent()) return RedirectToAction("Login", "Home");

            int? standardId = HttpContext.Session.GetInt32("StandardId");
            if (standardId == null) return RedirectToAction("Login", "Home");

            var studentId = HttpContext.Session.GetInt32("UserId");
            var student = await _context.Students.Include(s => s.Standard).FirstOrDefaultAsync(s => s.UserId == studentId);
            ViewBag.StudentName = student?.FullName ?? HttpContext.Session.GetString("Username");
            ViewBag.StandardName = student?.Standard?.Name ?? "N/A";

            // Stats
            var totalMaterials = await _context.Materials.CountAsync(m => m.StandardId == student.StandardId);
            var totalAssignments = await _context.Assignments.Include(a => a.Course).CountAsync(a => a.Course.StandardId == student.StandardId);
            var totalSubjects = await _context.Materials.Where(m => m.StandardId == student.StandardId).Select(m => m.Subject).Distinct().CountAsync();

            ViewBag.TotalMaterials = totalMaterials;
            ViewBag.TotalAssignments = totalAssignments;
            ViewBag.TotalSubjects = totalSubjects;

            // Recent Items
            var recentMaterials = await _context.Materials.Where(m => m.StandardId == student.StandardId)
                .OrderByDescending(m => m.CreatedAt).Take(3).ToListAsync();
            
            var recentAssignments = await _context.Assignments.Include(a => a.Course).Where(a => a.Course.StandardId == student.StandardId)
                .OrderByDescending(a => a.CreatedAt).Take(3).ToListAsync();

            ViewBag.RecentMaterials = recentMaterials;
            ViewBag.RecentAssignments = recentAssignments;

            return View();
        }

        public IActionResult Profile()
        {
            return View();
        }

        public IActionResult Progress()
        {
            return View();
        }
    }
}
