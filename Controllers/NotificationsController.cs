using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using EduFlow.Models;
using EduFlow.Database;
using Microsoft.EntityFrameworkCore;
using EduFlow.Filters;

namespace EduFlow.Controllers
{
    public class NotificationsController : Controller
    {
        private readonly EduFlowDB _context;

        public NotificationsController(EduFlowDB context)
        {
            _context = context;
        }

        [EduFlowAuthorize(Roles = "Student")]
        public async Task<IActionResult> StudentNotifications()
        {
            int? standardId = HttpContext.Session.GetInt32("StandardId");
            
            var notifications = await _context.Notifications
                .Where(n => n.StandardId == 0 || n.StandardId == standardId)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();
                
            return View("../Student/Notifications", notifications);
        }

        [EduFlowAuthorize(Roles = "Admin")]
        public async Task<IActionResult> AdminNotifications()
        {

            ViewBag.Standards = await _context.Standards.ToListAsync();
            var notifications = await _context.Notifications.Include(n => n.Standard).OrderByDescending(n => n.CreatedAt).ToListAsync();
            return View("../Admin/Notifications", notifications);
        }

        [HttpPost]
        [EduFlowAuthorize(Roles = "Admin")]
        public async Task<IActionResult> Create(NotificationModel notification)
        {

            notification.CreatedBy = HttpContext.Session.GetInt32("UserId") ?? 0;
            notification.CreatedAt = DateTime.Now;
            
            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(AdminNotifications));
        }

        [HttpPost]
        [EduFlowAuthorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(NotificationModel notification)
        {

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
        [EduFlowAuthorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {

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
