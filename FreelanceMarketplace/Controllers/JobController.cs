using FreelanceMarketplace.Data;
using FreelanceMarketplace.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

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


        // client creates jobs 
        //authorizes that only client can create the job
        //this makes sure that only client can create jobs 
        //Stops EF from: Trying to insert new user,   Tracking that object
        [Authorize(Roles = "Client")]
        [HttpPost]
        public async Task<IActionResult> CreateJob(CreateJobDto dto)
        {
            //  Get user ID from token
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            var job = new Job
            {
                Title = dto.Title,
                Description = dto.Description,
                Budget = dto.Budget,
                Status = JobStatus.Open,
                ClientId = userId,
                Category = dto.Category//  FIX
            };

            _db.Jobs.Add(job);
            await _db.SaveChangesAsync();

            return Ok(job);
        }

        [HttpGet]
        public async Task<IActionResult> GetJobs(
        [FromQuery] FreelancerCategory? category, // ?? Added this
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 5) // ?? Changed to 5
        {
            var query = _db.Jobs.AsQueryable();

            // ?? Added filtering logic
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


        // ADD THIS: Get ONE job details by ID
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

        // ADD THIS: Get only the jobs belonging to the logged-in Client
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



        //assign freelancer for the job
        [Authorize(Roles = "Client")] //authorizes only client can assign the job
        [HttpPost("assign")]
        public async Task<IActionResult> AssignFreelancer(int jobId, int freelancerId)
        {

            var job = await _db.Jobs.FindAsync(jobId);
            if (job == null)
            {
                return BadRequest("Job not found");
            }

            //  Extract the logged-in User's ID from their token
            var loggedInUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

            //  RESOURCE AUTHORIZATION: Check if this user actually owns this job!
            if (job.ClientId != loggedInUserId)
            {
                return StatusCode(403, "You are not authorized to assign a freelancer to a job you didn't create.");
            }

            var user = await _db.Users.FindAsync(freelancerId);
            if (user == null)
            {
                return BadRequest("Freelancer not found");
            }

            if (user.Role != UserRole.Freelancer)
            {
                return BadRequest("Only freelancers can be assigned");
            }

            // Ensure they actually applied for the job!
            bool hasApplied =await _db.JobApplications.AnyAsync(a => a.JobId == jobId && a.FreelancerId == freelancerId);

            if (!hasApplied)
            {
                return BadRequest("You cannot assign a freelancer who has not applied to this job!");
            }


            //  IMPORTANT: Check if already assigned
            if (job.AssignedFreelancerId != null)  //Prevents: Multiple freelancers being assigned

            {
                return BadRequest("Freelancer already assigned to this job");
            }

            job.AssignedFreelancerId = freelancerId;
            job.Status = JobStatus.InProgress;
            await _db.SaveChangesAsync();

            return Ok("Freelancer assigned successfully");
        }


        [Authorize(Roles = "Client")] //authorize only client is allowed to mark the job completed
        [HttpPost("complete")]
        public async Task<IActionResult> CompleteJob(int jobId)
        {
            var job = await _db.Jobs.FindAsync(jobId);

            if (job == null)
                return BadRequest("Job not found");

            var loggedInUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
            //  RESOURCE AUTHORIZATION: Check ownership
            if (job.ClientId != loggedInUserId)
            {
                return StatusCode(403, "You can only complete your own jobs.");
            }

            if (job.AssignedFreelancerId == null)
                return BadRequest("Job not assigned");

            // Optional safety check
            if (job.Status == JobStatus.Completed)
                return BadRequest("Job already completed");


            job.Status = JobStatus.Completed;
            await _db.SaveChangesAsync();

            return Ok("Job marked as completed");
        }

        // delete a posted job
        [Authorize(Roles = "Client")]
        [HttpDelete("{jobId}")]
        public async Task<IActionResult> DeleteJob(int jobId)
        {
            // 1. Locate the job in the database
            var job = _db.Jobs.Find(jobId);
            if (job == null)
            {
                return NotFound("Job not found");
            }

            // 2. RESOURCE AUTHORIZATION: Validate that the client pushing the delete button actually owns the job.
            var loggedInUserId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);
            if (job.ClientId != loggedInUserId)
            {
                return StatusCode(403, "You can only delete jobs that you created.");
            }

            // 3. BUSINESS LOGIC: We prevent clients from erasing jobs that people are already working on.
            if (job.Status != JobStatus.Open || job.AssignedFreelancerId != null)
            {
                return BadRequest("You cannot delete a job that is already in progress or completed.");
            }

            // 4. EXECUTE DELETION
            _db.Jobs.Remove(job);
            _db.SaveChanges();

            return Ok("Job successfully deleted");
        }


        // client can edit the job posted 
        [Authorize(Roles = "Client")]
        [HttpPut("{jobId}")]
        public async Task<IActionResult> UpdateJob(int jobId, CreateJobDto dto)
        {
            // 1. Locate the job in the database
            var job = await _db.Jobs.FindAsync(jobId);
            if (job == null)
            {
                return NotFound("Job not found.");
            }

            // 2. RESOURCE AUTHORIZATION: Validate that the client pushing the edit button actually owns this job!
            var loggedInUserId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);
            if (job.ClientId != loggedInUserId)
            {
                return StatusCode(403, "You can only edit jobs that you created.");
            }

            // 3. BUSINESS LOGIC: We prevent clients from editing the agreement if a freelancer is already assigned.
            if (job.Status != JobStatus.Open || job.AssignedFreelancerId != null)
            {
                return BadRequest("You cannot edit a job that is already in progress or completed. The job description is locked.");
            }

            // 4. EXECUTE UPDATE
            job.Title = dto.Title;
            job.Description = dto.Description;
            job.Budget = dto.Budget;

            await _db.SaveChangesAsync(); // Entity Framework automatically detects what changed and updates the database!

            return Ok(job);
        }


    }
}