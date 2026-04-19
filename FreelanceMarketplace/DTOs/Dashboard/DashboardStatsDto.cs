namespace FreelanceMarketplace.DTOs.Dashboard
{
    public class AdminDashboardDto
    {
        public int TotalUsers { get; set; }
        public int TotalJobs { get; set; }
        public int ActiveFreelancers { get; set; }
        public decimal TotalSystemPayments { get; set; }
    }

    public class ClientDashboardDto
    {
        public int JobsPosted { get; set; }
        public int ActiveContracts { get; set; }
        public decimal TotalSpent { get; set; }
    }

    public class FreelancerDashboardDto
    {
        public int TotalApplications { get; set; }
        public int JobsCompleted { get; set; }
        public decimal TotalEarnings { get; set; }
    }
}
