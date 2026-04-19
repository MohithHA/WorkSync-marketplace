using FreelanceMarketplace.Models;

public class PublicUserDto
{
    public int Id { get; set; }
    public string Name { get; set; }
    public UserRole Role { get; set; }
    public string? Skills { get; set; }
    public FreelancerCategory? Category { get; set; }
}
