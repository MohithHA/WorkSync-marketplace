using FreelanceMarketplace.Data;
using FreelanceMarketplace.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Security.Claims;

namespace FreelanceMarketplace.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class JobController : ControllerBase
    {
        private readonly AppDbContext _db;

        public JobController(AppDbContext db)
        {
            _db = db;
        }

        [Authorize(Roles = "Client")]
        [HttpPost]
        public async Task<IActionResult> CreateJob(CreateJobDto dto)
        {
            var userIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId))
            {
                return Unauthorized();
            }

            var job = new Job
            {
                Title = dto.Title,
                Description = dto.Description,
                Budget = dto.Budget,
                Status = JobStatus.Open,
                ClientId = userId,
                Category = dto.Category
            };

            _db.Jobs.Add(job);
            await _db.SaveChangesAsync();
            return Ok(job);
        }

        [HttpGet]
        public async Task<IActionResult> GetJobs(
        [FromQuery] FreelancerCategory? category,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10)
        {
            var query = _db.Jobs.AsQueryable();

            if (category.HasValue)
            {
                query = query.Where(j => j.Category == category.Value);
            }

            var jobs = await query
                .Include(j => j.Client)
                .OrderByDescending(j => j.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(j => new JobDto
                {
                    Id = j.Id,
                    Title = j.Title,
                    Description = j.Description,
                    Budget = j.Budget,
                    Status = j.Status,
                    ClientId = j.ClientId,
                    ClientName = j.Client.Name,
                    Category = j.Category
                })
                .ToListAsync();

            return Ok(jobs);
        }

        [HttpGet("{jobId}")]
        public async Task<IActionResult> GetJobById(int jobId)
        {
            var job = await _db.Jobs
                .Include(j => j.Client)
                .FirstOrDefaultAsync(j => j.Id == jobId);

            if (job == null) return NotFound("Job not found");

            return Ok(new JobDto
            {
                Id = job.Id,
                Title = job.Title,
                Description = job.Description,
                Budget = job.Budget,
                Status = job.Status,
                ClientId = job.ClientId,
                ClientName = job.Client.Name,
                Category = job.Category
            });
        }

        [Authorize(Roles = "Client")]
        [HttpGet("my-jobs")]
        public async Task<IActionResult> GetMyJobs()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            var jobs = await _db.Jobs
                .Where(j => j.ClientId == userId)
                .OrderByDescending(j => j.Id)
                .ToListAsync();

            return Ok(jobs);
        }

        [Authorize(Roles = "Client")]
        [HttpPost("assign")]
        public async Task<IActionResult> AssignFreelancer(int jobId, int freelancerId)
        {
            var job = await _db.Jobs.FindAsync(jobId);
            if (job == null) return BadRequest("Job not found");

            var loggedInUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            if (job.ClientId != loggedInUserId)
            {
                return StatusCode(403, "You are not authorized to assign a freelancer to a job you didn't create.");
            }

            var user = await _db.Users.FindAsync(freelancerId);
            if (user == null) return BadRequest("Freelancer not found");

            if (user.Role != UserRole.Freelancer)
            {
                return BadRequest("Only freelancers can be assigned");
            }

            bool hasApplied = await _db.JobApplications.AnyAsync(a => a.JobId == jobId && a.FreelancerId == freelancerId);

            if (!hasApplied)
            {
                return BadRequest("You cannot assign a freelancer who has not applied to this job!");
            }

            if (job.AssignedFreelancerId != null)
            {
                return BadRequest("Freelancer already assigned to this job");
            }

            job.AssignedFreelancerId = freelancerId;
            job.Status = JobStatus.InProgress;
            await _db.SaveChangesAsync();

            return Ok("Freelancer assigned successfully");
        }

        [Authorize(Roles = "Client")]
        [HttpPost("complete")]
        public async Task<IActionResult> CompleteJob(int jobId)
        {
            var job = await _db.Jobs.FindAsync(jobId);

            if (job == null) return BadRequest("Job not found");

            var loggedInUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            if (job.ClientId != loggedInUserId)
            {
                return StatusCode(403, "You can only complete your own jobs.");
            }

            if (job.AssignedFreelancerId == null) return BadRequest("Job not assigned");

            if (job.Status == JobStatus.Completed) return BadRequest("Job already completed");

            job.Status = JobStatus.Completed;
            await _db.SaveChangesAsync();

            return Ok("Job marked as completed");
        }

        [Authorize(Roles = "Client")]
        [HttpDelete("{jobId}")]
        public async Task<IActionResult> DeleteJob(int jobId)
        {
            var job = _db.Jobs.Find(jobId);
            if (job == null) return NotFound("Job not found");

            var loggedInUserId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);
            if (job.ClientId != loggedInUserId)
            {
                return StatusCode(403, "You can only delete jobs that you created.");
            }

            if (job.Status != JobStatus.Open || job.AssignedFreelancerId != null)
            {
                return BadRequest("You cannot delete a job that is already in progress or completed.");
            }

            _db.Jobs.Remove(job);
            _db.SaveChanges();

            return Ok("Job successfully deleted");
        }

        [Authorize(Roles = "Client")]
        [HttpPut("{jobId}")]
        public async Task<IActionResult> UpdateJob(int jobId, CreateJobDto dto)
        {
            var job = await _db.Jobs.FindAsync(jobId);
            if (job == null) return NotFound("Job not found.");

            var loggedInUserId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);
            if (job.ClientId != loggedInUserId)
            {
                return StatusCode(403, "You can only edit jobs that you created.");
            }

            if (job.Status != JobStatus.Open || job.AssignedFreelancerId != null)
            {
                return BadRequest("You cannot edit a job that is already in progress or completed. The job description is locked.");
            }

            job.Title = dto.Title;
            job.Description = dto.Description;
            job.Budget = dto.Budget;
            await _db.SaveChangesAsync();
            return Ok(job);
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("admin/{jobId}")]
        public async Task<IActionResult> AdminDeleteJob(int jobId)
        {
            var job = await _db.Jobs.FindAsync(jobId);
            if (job == null) return NotFound("Job not found.");

            _db.Jobs.Remove(job);
            await _db.SaveChangesAsync();
            return Ok("Job successfully removed by moderator.");
        }
    }
}