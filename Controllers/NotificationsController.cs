using Microsoft.AspNetCore.Mvc;
using EduFlow.Database;
using EduFlow.Models;
using Microsoft.EntityFrameworkCore;

namespace EduFlow.Controllers
{
    public class NotificationsController : Controller
    {
        private readonly EduFlowDB _context;

        public NotificationsController(EduFlowDB context)
        {
            _context = context;
        }

        private bool IsAdmin()
        {
            return HttpContext.Session.GetString("UserRole") == "Admin";
        }

        public async Task<IActionResult> StudentNotifications()
        {
            int? standardId = HttpContext.Session.GetInt32("StandardId");
            
            var notifications = await _context.Notifications
                .Where(n => n.StandardId == 0 || n.StandardId == standardId)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();
                
            return View("../Student/Notifications", notifications);
        }

        public async Task<IActionResult> AdminNotifications()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            ViewBag.Standards = await _context.Standards.ToListAsync();
            var notifications = await _context.Notifications.Include(n => n.Standard).OrderByDescending(n => n.CreatedAt).ToListAsync();
            return View("../Admin/Notifications", notifications);
        }

        [HttpPost]
        public async Task<IActionResult> Create(NotificationModel notification)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            notification.CreatedBy = HttpContext.Session.GetInt32("UserId") ?? 0;
            notification.CreatedAt = DateTime.Now;
            
            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(AdminNotifications));
        }

        [HttpPost]
        public async Task<IActionResult> Edit(NotificationModel notification)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            var existing = await _context.Notifications.FindAsync(notification.Id);
            if (existing != null)
            {
                existing.Title = notification.Title;
                existing.Message = notification.Message;
                existing.Type = notification.Type;
                existing.StandardId = notification.StandardId;
                existing.ExpiresAt = notification.ExpiresAt;
                
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(AdminNotifications));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Home");

            var notification = await _context.Notifications.FindAsync(id);
            if (notification != null)
            {
                _context.Notifications.Remove(notification);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(AdminNotifications));
        }
    }
}
