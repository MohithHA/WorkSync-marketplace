using System.ComponentModel.DataAnnotations;

public class ApplyJobDto
{
    [Required(ErrorMessage = "You must specify which job you are applying for.")]
    public int JobId { get; set; }

    [Required(ErrorMessage = "A proposal is required!")]
    [MinLength(50, ErrorMessage = "Please write a more detailed proposal (at least 50 characters).")]
    public string Proposal { get; set; }

    [Required]
    [Range(5, 50000, ErrorMessage = "Bid amount must be realistic (between $5 and $50,000).")]
    public decimal BidAmount { get; set; }
}
