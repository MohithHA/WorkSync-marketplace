using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FreelanceMarketplace.Data;
using FreelanceMarketplace.Models;
using FreelanceMarketplace.DTOs.Dashboard;
using System.Security.Claims;

namespace FreelanceMarketplace.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Every dashboard requires you to be logged in
    public class DashboardController : ControllerBase
    {
        private readonly AppDbContext _db;

        public DashboardController(AppDbContext db)
        {
            _db = db;
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("admin")] // Only a high-level Client/Admin can see platform totals
        public async Task<IActionResult> GetAdminStats()
        {
            var stats = new AdminDashboardDto
            {
                TotalUsers = await _db.Users.CountAsync(),
                TotalJobs = await _db.Jobs.CountAsync(),
                ActiveFreelancers = await _db.Users.CountAsync(u => u.Role == UserRole.Freelancer),
                TotalSystemPayments = await _db.Payments.SumAsync(p => p.Amount)
            };

            return Ok(stats);
        }

        [Authorize(Roles = "Client")]
        [HttpGet("client")]
        public async Task<IActionResult> GetClientStats()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            var stats = new ClientDashboardDto
            {
                JobsPosted = await _db.Jobs.CountAsync(j => j.ClientId == userId),
                ActiveContracts = await _db.Jobs.CountAsync(j => j.ClientId == userId && j.Status == JobStatus.InProgress),
                TotalSpent = await _db.Payments.Where(p => p.Job.ClientId == userId).SumAsync(p => p.Amount)
            };

            return Ok(stats);
        }

        [Authorize(Roles = "Freelancer")]
        [HttpGet("freelancer")]
        public async Task<IActionResult> GetFreelancerStats()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            var stats = new FreelancerDashboardDto
            {
                TotalApplications = await _db.JobApplications.CountAsync(a => a.FreelancerId == userId),
                JobsCompleted = await _db.Jobs.CountAsync(j => j.AssignedFreelancerId == userId && j.Status == JobStatus.Completed),
                TotalEarnings = await _db.Payments.Where(p => p.Job.AssignedFreelancerId == userId).SumAsync(p => p.Amount)
            };

            return Ok(stats);
        }
    }
}
