using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using EduFlow.Models;
using EduFlow.Database;
using Microsoft.EntityFrameworkCore;
using EduFlow.Filters;

namespace EduFlow.Controllers
{
    [EduFlowAuthorize(Roles = "Admin")]
    public class PaymentsController : Controller
    {
        private readonly EduFlowDB _context;

        public PaymentsController(EduFlowDB context)
        {
            _context = context;
        }


        public async Task<IActionResult> AdminPayments()
        {

            var payments = await _context.Payments
                .Include(p => p.Student)
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();

            ViewBag.Students = await _context.Students.Where(s => s.Status == "Active").ToListAsync();
            return View("../Admin/Payments", payments);
        }

        [HttpPost]
        public async Task<IActionResult> Create(PaymentModel payment)
        {

            try
            {
                if (payment.StudentId > 0 && payment.Amount > 0)
                {
                    payment.Id = null; // Ensure creation
                    payment.PaymentDate = DateTime.Now;
                    _context.Payments.Add(payment);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Payment recorded successfully!";
                }
                else
                {
                    TempData["Error"] = "Invalid student or amount.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error recording payment: " + ex.Message;
            }

            return RedirectToAction("AdminPayments");
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {

            try
            {
                var payment = await _context.Payments.FindAsync(id);
                if (payment != null)
                {
                    _context.Payments.Remove(payment);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Payment deleted successfully.";
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error deleting payment: " + ex.Message;
            }

            return RedirectToAction("AdminPayments");
        }
    }
}
