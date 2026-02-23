using Microsoft.AspNetCore.Mvc;

namespace EduFlow.Controllers
{
    public class NotificationsController : Controller
    {
        public IActionResult StudentNotifications()
        {
            return View("../Student/Notifications");
        }

        public IActionResult AdminNotifications()
        {
            return View("../Admin/Notifications");
        }
    }
}
