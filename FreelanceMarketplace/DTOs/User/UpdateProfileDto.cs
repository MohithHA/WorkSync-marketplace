using FreelanceMarketplace.Models;
using System.ComponentModel.DataAnnotations;

namespace FreelanceMarketplace.Controllers
{
    public class UpdateProfileDto
    {
        [Required]
        [MaxLength(50)]
        public string Name { get; set; }

        public string? Email { get; set; }

        public string? Skills { get; set; }

        public FreelancerCategory? Category { get; set; }
    }
}
