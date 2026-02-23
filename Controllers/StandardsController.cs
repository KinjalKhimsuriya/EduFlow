using Microsoft.AspNetCore.Mvc;

namespace EduFlow.Controllers
{
    public class StandardsController : Controller
    {
        public IActionResult Index()
        {
            return View("../Admin/Standards");
        }
    }
}
