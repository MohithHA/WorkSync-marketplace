using System.ComponentModel.DataAnnotations;

namespace FreelanceMarketplace.DTOs.Payment
{
    public class CheckoutJobRequest
    {
        [Required]
        public int JobId { get; set; }
    }
}
