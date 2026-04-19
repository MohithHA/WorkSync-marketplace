public class JobApplicationDto
{
    public int Id { get; set; }
    public int JobId { get; set; }
    public string JobTitle { get; set; } // 🚀 New: Human readable title
    public int FreelancerId { get; set; }
    public string FreelancerName { get; set; } // 🚀 New: Who sent the bid?
    public string Proposal { get; set; }
    public decimal BidAmount { get; set; }
    public string JobStatus { get; set; }

}
