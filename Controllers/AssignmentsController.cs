using Microsoft.AspNetCore.Mvc;

namespace EduFlow.Controllers
{
    public class AssignmentsController : Controller
    {
        public IActionResult StudentAssignments()
        {
            return View("../Student/Assignments");
        }
        public IActionResult AdminAssignments()
        {
            return View("../Admin/Assignments");
        }
    }
}
