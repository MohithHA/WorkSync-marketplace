using FreelanceMarketplace.Data;
using FreelanceMarketplace.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;


namespace FreelanceMarketplace.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PaymentController : ControllerBase
    {
        private readonly AppDbContext _db;

        public PaymentController(AppDbContext db)
        {
            _db = db;
        }

        /*
        [Authorize(Roles = "Client")]
        [HttpPost]
        public async Task<IActionResult> MakePayment(CreatePaymentDto dto)
        {
            // Added await and Async
            var job = await _db.Jobs.FindAsync(dto.JobId);

            if (job == null) return NotFound("Job not found");

            var loggedInUserId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);
            if (job.ClientId != loggedInUserId) return StatusCode(403, "You can only pay for your own jobs.");

            if (job.Status != JobStatus.Completed) return BadRequest("Payment can only be made for completed jobs.");

            var payment = new Payment
            {
                JobId = dto.JobId,
                Amount = job.Budget, // We fixed this in the last step!
                Status = "Completed",
                PaymentDate = DateTime.Now
            };

            _db.Payments.Add(payment);

            // Added await and Async
            await _db.SaveChangesAsync();

            return Ok("Payment successful.");
        }
        */

        [Authorize] // <-- Note: We removed (Roles = "Client") so both can use it!
        [HttpGet]
        public async Task<IActionResult> GetPayments()
        {
            var loggedInUserId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

            var query = _db.Payments
                .Include(p => p.Job)
                .ThenInclude(j => j.Client)
                .AsQueryable();

            // 1. Filter the database depending on who is asking
            if (role == "Client")
            {
                query = query.Where(p => p.Job.ClientId == loggedInUserId);
            }
            else if (role == "Freelancer")
            {
                query = query.Where(p => p.Job.AssignedFreelancerId == loggedInUserId);
            }
            else
            {
                return Forbid();
            }

            // 2. Map the data directly into our shiny new DTO
            var payments = await query.Select(p => new PaymentDto
            {
                Id = p.Id,
                JobTitle = p.Job.Title,
                Amount = p.Amount,
                Status = p.Status,
                PaymentDate = p.PaymentDate,
                FromWhom = p.Job.Client.Name,
                // Since Job didn't have a direct Freelancer relation mapped, we do a quick sub-query!
                ToWhom = _db.Users.Where(u => u.Id == p.Job.AssignedFreelancerId).Select(u => u.Name).FirstOrDefault()
            })
            .OrderByDescending(p => p.PaymentDate) // Newest first!
            .ToListAsync();

            return Ok(payments);
        }
    }
}