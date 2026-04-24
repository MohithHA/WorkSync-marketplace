namespace FreelanceMarketplace.Models
{
    public class User
    {
        public string? Skills { get; set; }
        public string PasswordHash { get; set; }
        public int Id { get; set; }

        public string Name { get; set; }

        public string Email { get; set; }

        public UserRole Role { get; set; } // Client or Freelancer
        public FreelancerCategory? Category { get; set; }
        public UserStatus Status { get; set; } = UserStatus.Active; // Users are Active by default

    }
}