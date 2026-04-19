using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stripe.Checkout;
using Stripe;
using FreelanceMarketplace.Data;
using FreelanceMarketplace.Models;
using FreelanceMarketplace.DTOs.Payment;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace FreelanceMarketplace.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class StripeController : ControllerBase
    {
        private readonly IConfiguration _config;
        private readonly AppDbContext _db;

        public StripeController(IConfiguration config, AppDbContext db)
        {
            _config = config;
            _db = db;
        }

        //CREATE THE PAYMENT LINK ---
        [Authorize(Roles = "Client")]
        [HttpPost("create-checkout-session")]
        public async Task<IActionResult> CreateCheckoutSession([FromBody] CheckoutJobRequest request)
        {
            StripeConfiguration.ApiKey = _config["Stripe:SecretKey"];

            // 1. Find the Job and verify ownership
            var job = await _db.Jobs.FindAsync(request.JobId);
            if (job == null) return NotFound("Job not found");

            var loggedInUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            if (job.ClientId != loggedInUserId) return StatusCode(403, "You only pay for your own jobs.");

            // 2. NEW LOGIC: Find the BidAmount the client actually agreed to
            if (job.AssignedFreelancerId == null)
                return BadRequest("No freelancer was ever assigned to this job.");

            var acceptedApplication = await _db.JobApplications
                .FirstOrDefaultAsync(a => a.JobId == job.Id && a.FreelancerId == job.AssignedFreelancerId);

            if (acceptedApplication == null)
                return BadRequest("The accepted bid application could not be found.");

            // 3. Define the Stripe Checkout experience
            var domain = "https://localhost:7228";

            var options = new SessionCreateOptions
            {
                PaymentMethodTypes = new List<string> { "card" },
                LineItems = new List<SessionLineItemOptions>
        {
            new SessionLineItemOptions
            {
                PriceData = new SessionLineItemPriceDataOptions
                {
                    // FIXED: We now use acceptedApplication.BidAmount instead of job.Budget
                    UnitAmount = (long)(acceptedApplication.BidAmount * 100),
                    Currency = "usd",
                    ProductData = new SessionLineItemPriceDataProductDataOptions
                    {
                        Name = $"Freelance Payment: {job.Title}",
                        Description = $"Final Bid Amount agreed with Freelancer"
                    },
                },
                Quantity = 1,
            },
        },
                Mode = "payment",
                SuccessUrl = domain + "/api/Stripe/payment-success?sessionId={CHECKOUT_SESSION_ID}",
                CancelUrl = domain + "/api/Stripe/payment-canceled",
                Metadata = new Dictionary<string, string>
        {
            { "JobId", job.Id.ToString() }
        }
            };

            var service = new SessionService();
            Session session = await service.CreateAsync(options);

            return Ok(new { sessionId = session.Id, paymentUrl = session.Url });
        }


        // VERIFY AND SAVE THE PAYMENT ---
        [HttpGet("payment-success")]
        public async Task<IActionResult> PaymentSuccess([FromQuery] string sessionId)
        {
            StripeConfiguration.ApiKey = _config["Stripe:SecretKey"];
            var service = new SessionService();
            Session session = await service.GetAsync(sessionId);

            if (session.PaymentStatus == "paid")
            {
                var jobId = int.Parse(session.Metadata["JobId"]);

                var paymentExists = await _db.Payments.AnyAsync(p => p.JobId == jobId);

                if (!paymentExists)
                {
                    var payment = new Payment
                    {
                        JobId = jobId,
                        Amount = (decimal)session.AmountTotal / 100,
                        Status = "Completed",
                        PaymentDate = DateTime.Now
                    };

                    _db.Payments.Add(payment);

                    var job = await _db.Jobs.FindAsync(jobId);
                    if (job != null) job.Status = JobStatus.Completed;

                    await _db.SaveChangesAsync();
                }

                return Redirect("http://localhost:4200/payment-success");
            }

            return BadRequest("❌ Payment verification failed.");
        }

        // HANDLE CANCELLATION ---
        [HttpGet("payment-canceled")]
        public IActionResult PaymentCanceled()
        {
            return BadRequest("⚠️ Payment was canceled by the user.");
        }
    }
}
