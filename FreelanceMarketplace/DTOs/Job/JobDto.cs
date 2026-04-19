using FreelanceMarketplace.Models;

public class JobDto
{
    public int Id { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
    public decimal Budget { get; set; }
    public JobStatus Status { get; set; }
    public int ClientId { get; set; }
    public string ClientName { get; set; }
    public FreelancerCategory Category { get; set; }

}