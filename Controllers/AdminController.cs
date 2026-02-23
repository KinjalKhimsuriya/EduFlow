using Microsoft.AspNetCore.Mvc;

namespace EduFlow.Controllers
{
    public class AdminController : Controller
    {
        public IActionResult Dashboard()
        {
            return View();
        }

        public IActionResult Students()
        {
            return View();
        }
    }
}
