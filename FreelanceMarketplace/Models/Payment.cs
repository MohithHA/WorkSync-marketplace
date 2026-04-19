namespace FreelanceMarketplace.Models
{
    public class Payment
    {
        public int Id { get; set; }

        public int JobId { get; set; }

        public decimal Amount { get; set; }

        public string Status { get; set; } // Pending / Completed

        public DateTime PaymentDate { get; set; }

        // Navigation
        public Job Job { get; set; }
    }
}