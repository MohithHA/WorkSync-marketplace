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
    public class JobApplicationController : ControllerBase
    {
        private readonly AppDbContext _db;

        public JobApplicationController(AppDbContext db)
        {
            _db = db;
        }

        [Authorize(Roles = "Freelancer")]
        [HttpPost]
        public async Task<IActionResult> Apply(ApplyJobDto dto) // Changed to async Task
        {
            var freelancerId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);

            // Swap out Any for await AnyAsync
            bool hasApplied = await _db.JobApplications.AnyAsync(a => a.JobId == dto.JobId && a.FreelancerId == freelancerId);
            if (hasApplied) return BadRequest("You have already applied to this job.");

            // Swap out Find for await FindAsync
            var job = await _db.Jobs.FindAsync(dto.JobId);
            if (job == null) return NotFound("Job not found");
            if (job.Status != JobStatus.Open) return BadRequest("You can only apply to open jobs.");

            var application = new JobApplication
            {
                JobId = dto.JobId,
                FreelancerId = freelancerId,
                Proposal = dto.Proposal,
                BidAmount = dto.BidAmount
            };

            _db.JobApplications.Add(application);

            // Swap out SaveChanges for await SaveChangesAsync
            await _db.SaveChangesAsync();

            return Ok("Application submitted successfully.");
        }


        [Authorize]
        [HttpGet]
        public async Task<IActionResult> GetApplications() // Changed to async Task
        {
            var loggedInUserId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

            var query = _db.JobApplications.AsQueryable();

            if (role == "Freelancer")
            {
                query = query.Where(a => a.FreelancerId == loggedInUserId);
            }
            else if (role == "Client")
            {
                query = query.Where(a => a.Job.ClientId == loggedInUserId);
            }

          
            var apps = await query
                .Include(a => a.Job)         // 🚀 Join with Job table
                .Include(a => a.Freelancer)  // 🚀 Join with User table
                .Select(a => new JobApplicationDto
                {
                    Id = a.Id,
                    JobId = a.JobId,
                    JobTitle = a.Job.Title,       // 🚀 Grab the title
                    FreelancerId = a.FreelancerId,
                    FreelancerName = a.Freelancer.Name, // 🚀 Grab the name
                    Proposal = a.Proposal,
                    BidAmount = a.BidAmount,
                    JobStatus = a.Job.Status.ToString() // <--- Added JobStatus!
                }).ToListAsync();
            return Ok(apps);

        }



        // delete or with draw freelancer applications 
        [Authorize(Roles = "Freelancer")]
        [HttpDelete("{applicationId}")]
        public async Task<IActionResult> WithdrawApplication(int applicationId) // Changed to async Task
        {
            var application = await _db.JobApplications.FindAsync(applicationId); // await FindAsync

            if (application == null)
            {
                return NotFound("Application not found.");
            }

            var loggedInUserId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);
            if (application.FreelancerId != loggedInUserId)
            {
                return StatusCode(403, "You can only withdraw your own applications.");
            }

            var job = await _db.Jobs.FindAsync(application.JobId); // await FindAsync
            if (job != null && job.Status != JobStatus.Open)
            {
                return BadRequest("You cannot withdraw an application for a job that is already in progress or completed.");
            }

            _db.JobApplications.Remove(application);
            await _db.SaveChangesAsync(); // await SaveChangesAsync

            return Ok("Application successfully withdrawn.");
        }
    }
}