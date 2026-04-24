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

        public PaymentController(AppDbContext db)   //dependency injection
        {
            _db = db;
        }


        [Authorize] // both the client and freelancer can view payments
        [HttpGet]
        public async Task<IActionResult> GetPayments()
        {
            var loggedInUserId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

            var query = _db.Payments
                .Include(p => p.Job)
                .ThenInclude(j => j.Client)
                .AsQueryable();

            //  Filter the database depending on who is asking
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

            //  Map the data directly into our  new DTO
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