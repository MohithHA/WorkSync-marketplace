using System.ComponentModel.DataAnnotations;

namespace FreelanceMarketplace.Models
{
    public class Job
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Job title is required")]
        public string Title { get; set; }

        [Required(ErrorMessage = "Job description is required")]
        public string Description { get; set; }

        [Required(ErrorMessage = "Budget is required")]
        [Range(1, 1000000, ErrorMessage = "Budget must be between 1 and 1,000,000")]
        public decimal Budget { get; set; }

        public int ClientId { get; set; }

        // Navigation Property - Marked as nullable to avoid validation errors during POST
        public User? Client { get; set; }
        
        public int? AssignedFreelancerId { get; set; }

        public JobStatus Status { get; set; } 
        
        [Required(ErrorMessage = "Category is required")]
        public FreelancerCategory Category { get; set; }
    }
}