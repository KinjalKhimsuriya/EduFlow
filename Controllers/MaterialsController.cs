using Microsoft.AspNetCore.Mvc;
using EduFlow.Database;
using EduFlow.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.IO;

namespace EduFlow.Controllers
{
    public class MaterialsController : Controller
    {
        private readonly EduFlowDB _context;
        private readonly IWebHostEnvironment _environment;

        public MaterialsController(EduFlowDB context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        private bool IsAdmin()
        {
            return HttpContext.Session.GetString("UserRole") == "Admin";
        }

        public async Task<IActionResult> StudentMaterials()
        {
            if (HttpContext.Session.GetString("UserRole") != "Student") return RedirectToAction("Login", "Home");
            
            int? studentUserId = HttpContext.Session.GetInt32("UserId");
            var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == studentUserId);
            if (student == null) return RedirectToAction("Login", "Home");

            var materials = await _context.Materials.Include(m => m.Standard)
                .Where(m => m.StandardId == student.StandardId)
                .OrderByDescending(m => m.CreatedAt).ToListAsync();

            return View("../Student/Materials", materials);
        }

        public async Task<IActionResult> AdminMaterials()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            ViewBag.Standards = await _context.Standards.ToListAsync();
            var materials = await _context.Materials.Include(m => m.Standard).ToListAsync();
            return View("../Admin/Materials", materials);
        }

        [HttpPost]
        public async Task<IActionResult> Create(MaterialModel? material, IFormFile? file)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");
            
            if (material == null)
            {
                TempData["Error"] = "Form submission failed. Please try again.";
                return RedirectToAction(nameof(AdminMaterials));
            }

            try 
            {
                if (file != null && file.Length > 0)
                {
                    string uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads");
                    if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                    string uniqueFileName = Guid.NewGuid().ToString() + "_" + file.FileName;
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(fileStream);
                    }

                    material.FileUrl = "/uploads/" + uniqueFileName;
                    material.FileType = Path.GetExtension(file.FileName).TrimStart('.').ToUpper();
                }

                // Set mandatory fields
                material.UploadedBy = HttpContext.Session.GetInt32("UserId");
                material.CreatedAt = DateTime.Now;

                _context.Materials.Add(material);
                await _context.SaveChangesAsync();
                
                return RedirectToAction(nameof(AdminMaterials));
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error saving material: " + ex.Message;
                return RedirectToAction(nameof(AdminMaterials));
            }
        }

        [HttpPost]
        public async Task<IActionResult> Edit(MaterialModel material)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            try 
            {
                var existing = await _context.Materials.FindAsync(material.Id);
                if (existing != null)
                {
                    existing.Title = material.Title;
                    existing.Description = material.Description;
                    existing.StandardId = material.StandardId;
                    existing.Subject = material.Subject;
                    await _context.SaveChangesAsync();
                }
                return RedirectToAction(nameof(AdminMaterials));
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error updating material: " + ex.Message;
                return RedirectToAction(nameof(AdminMaterials));
            }
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            var material = await _context.Materials.FindAsync(id);
            if (material != null)
            {
                // Optionally delete physical file
                _context.Materials.Remove(material);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(AdminMaterials));
        }
    }
}
