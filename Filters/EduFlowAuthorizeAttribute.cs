using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace EduFlow.Filters
{
    public class EduFlowAuthorizeAttribute : ActionFilterAttribute
    {
        public string Roles { get; set; } = string.Empty;

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var session = context.HttpContext.Session;
            var userRole = session.GetString("UserRole");

            if (string.IsNullOrEmpty(userRole))
            {
                context.Result = new RedirectToActionResult("Login", "Home", null);
                return;
            }

            // Ensure ProfilePicture and Name are in session if possible
            if (string.IsNullOrEmpty(session.GetString("ProfilePicture")) || string.IsNullOrEmpty(session.GetString("FullName")))
            {
                var db = context.HttpContext.RequestServices.GetService<EduFlow.Database.EduFlowDB>();
                int? userId = session.GetInt32("UserId");
                if (db != null && userId.HasValue)
                {
                    if (userRole.Equals("Student", StringComparison.OrdinalIgnoreCase))
                    {
                        var student = db.Students.Include(s => s.Standard).FirstOrDefault(s => s.UserId == userId);
                        if (student != null)
                        {
                            session.SetString("ProfilePicture", student.ProfilePicture ?? "");
                            session.SetString("FullName", student.FullName ?? "");
                            session.SetString("StandardName", student.Standard?.Name ?? "N/A");
                            session.SetInt32("StandardId", student.StandardId ?? 0);
                        }
                    }
                    else if (userRole.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                    {
                        var admin = db.Admins.FirstOrDefault(a => a.UserId == userId);
                        if (admin != null)
                        {
                            session.SetString("ProfilePicture", admin.ProfilePicture ?? "");
                            session.SetString("FullName", admin.FullName ?? "");
                        }
                    }
                }
            }

            if (!string.IsNullOrEmpty(Roles))
            {
                var allowedRoles = Roles.Split(',').Select(r => r.Trim());
                if (!allowedRoles.Contains(userRole, StringComparer.OrdinalIgnoreCase))
                {
                    context.Result = new RedirectToActionResult("Login", "Home", null);
                }
            }

            base.OnActionExecuting(context);
        }
    }
}
