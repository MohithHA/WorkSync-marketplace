using System.ComponentModel.DataAnnotations;
using FreelanceMarketplace.Models;

public class RegisterDto
{
    [Required(ErrorMessage = "You must select a role.")]
    public UserRole Role { get; set; }    

    public string? Skills { get; set; }   // so skills can be attached during the initial registration POST request.

    [Required(ErrorMessage = "Name is required.")]
    [MaxLength(50, ErrorMessage = "Name cannot be longer than 50 characters.")]
    public string Name { get; set; }

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Please provide a valid email format like name@example.com.")]
    public string Email { get; set; }

    [Required(ErrorMessage = "Password is required.")]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters long for security.")]
    public string Password { get; set; }
    public FreelancerCategory? Category { get; set; }
}


