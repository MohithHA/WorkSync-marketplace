namespace FreelanceMarketplace.Models
{
    public class Job
    {
        public int Id { get; set; }

        public string Title { get; set; }

        public string Description { get; set; }

        public decimal Budget { get; set; }

        // Foreign Key , to understand which user created thsi job
        public int ClientId { get; set; }

        // Navigation Property
        public User Client { get; set; }
        public int? AssignedFreelancerId { get; set; }  //int "?" means nullable , initially it will be empty, Job initially has NO freelancer, Later it gets assigned

        public JobStatus Status { get; set; } // Open, InProgress, Completed of the job
        public FreelancerCategory Category { get; set; }
    }
}