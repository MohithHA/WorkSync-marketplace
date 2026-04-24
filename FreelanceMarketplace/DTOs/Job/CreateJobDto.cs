using System.ComponentModel.DataAnnotations;
using FreelanceMarketplace.Models;

public class CreateJobDto
{
    [Required(ErrorMessage = "Job title is required.")]
    [MaxLength(100, ErrorMessage = "Title must be under 100 characters.")]
    public string Title { get; set; }

    [Required(ErrorMessage = "Job description is required.")]
    [MinLength(20, ErrorMessage = "Please write a more descriptive job post (at least 20 characters).")]
    public string Description { get; set; }

    [Required]
    [Range(10, 100000, ErrorMessage = "Budget must be a realistic number between ?10 and ?100,000.")]
    public decimal Budget { get; set; }

    [Required(ErrorMessage = "Job category is required.")]
    public FreelancerCategory Category { get; set; }

}
