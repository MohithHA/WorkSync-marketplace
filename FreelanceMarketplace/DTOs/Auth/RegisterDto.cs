using FreelanceMarketplace.Models;
using System.ComponentModel.DataAnnotations;

namespace FreelanceMarketplace.Models
{
    public class RegisterDto
    {
        [Required(ErrorMessage = "Name is required")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        [RegularExpression(@"^[\w-\.]+@([\w-]+\.)+(gmail\.com|yahoo\.com|outlook\.com|hotmail\.com|professional\.com)$", 
            ErrorMessage = "Only Gmail, Yahoo, Outlook, and Professional email extensions are allowed.")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Password is required")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters long")] // 🚀 Increased to 8
        public string Password { get; set; }

        [Required]
        public UserRole Role { get; set; }

        public string? Skills { get; set; }
        public FreelancerCategory? Category { get; set; }
    }
}
