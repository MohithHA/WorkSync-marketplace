namespace FreelanceMarketplace.Models
{
    public class JobApplication
    {
        public int Id { get; set; }

        public int JobId { get; set; }

        public int FreelancerId { get; set; }

        public string Proposal { get; set; }

        public decimal BidAmount { get; set; }

        // Navigation
        public Job Job { get; set; }
        public User Freelancer { get; set; }
    }
}