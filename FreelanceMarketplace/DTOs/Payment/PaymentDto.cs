public class PaymentDto
{
    public int Id { get; set; }
    public string JobTitle { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; }
    public DateTime PaymentDate { get; set; }
    public string FromWhom { get; set; } // The Client's name
    public string ToWhom { get; set; }   // The Freelancer's name
}