using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduFlow.Models
{
    public class PaymentModel
    {
        public int? Id { get; set; }

        [Required]
        public int StudentId { get; set; }
        
        [ForeignKey("StudentId")]
        public virtual StudentModel? Student { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Required]
        public string TransactionId { get; set; } = string.Empty;

        public string PaymentMethod { get; set; } = "Cash"; // Card, Cash, UPI

        public string Status { get; set; } = "Completed"; // Completed, Pending, Failed

        public DateTime PaymentDate { get; set; } = DateTime.Now;
    }
}
