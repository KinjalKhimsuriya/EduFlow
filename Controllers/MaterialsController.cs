using Microsoft.AspNetCore.Mvc;

namespace EduFlow.Controllers
{
    public class MaterialsController : Controller
    {
        public IActionResult StudentMaterials()
        {
            //return View("~/Views/Student/Material.cshtml");
            return View("../Student/Materials");
        }

        public IActionResult AdminMaterials()
        {
            //return View("~/Views/Admin/Materials.cshtml");
            return View("../Admin/Materials");
        }
    }
}
