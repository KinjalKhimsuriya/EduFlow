using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EduFlow.Controllers
{
    public class StudentController : Controller
    {
        // GET: StudentController
        public IActionResult Dashboard()
        {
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
