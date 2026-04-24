using FreelanceMarketplace.Data;
using FreelanceMarketplace.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FreelanceMarketplace.Controllers
{
    // The new DTO for Freelancers
    public class FreelancerProfileDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string? Skills { get; set; }
        public FreelancerCategory? Category { get; set; }
    }

    [Route("api/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {
        private readonly AppDbContext _db;

        public UserController(AppDbContext db)
        {
            _db = db;
        }


        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetUsers([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10)
        {
            var users = await _db.Users
                .OrderByDescending(u => u.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(u => new UserDto
                {
                    Id = u.Id,
                    Name = u.Name,
                    Email = u.Email,
                    Role = u.Role,
                    Status = u.Status.ToString()
                })
                .ToListAsync();

            return Ok(users);
        }



        [Authorize]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetUser(int id) // Notice 'async Task'
        {
            // Added 'await' and 'FirstOrDefaultAsync'
            var user = await _db.Users
                .Where(u => u.Id == id)
                .Select(u => new PublicUserDto
                {
                    Id = u.Id,
                    Name = u.Name,
                    Role = u.Role,
                    Skills = u.Skills,
                    Category = u.Category
                })
                .FirstOrDefaultAsync();

            if (user == null)
                return NotFound();

            return Ok(user);
        }



        
        [HttpGet("freelancers")]
        public async Task<IActionResult> GetFreelancers(
        [FromQuery] FreelancerCategory? category, // NEW: Allow filtering by category!
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 5)
        {
            // 1. Start with the base query (All Freelancers)
            var query = _db.Users.Where(user => user.Role == UserRole.Freelancer);

            // 2. If the user provided a category, filter the query!
            if (category.HasValue)
            {
                query = query.Where(user => user.Category == category.Value);
            }

            // 3. Apply pagination and selection
            var freelancers = await query
                .OrderByDescending(u => u.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(f => new FreelancerProfileDto
                {
                    Id = f.Id,
                    Name = f.Name,
                    Email = f.Email,
                    Skills = f.Skills,
                    Category = f.Category // Ensure this is mapped!
                })
                .ToListAsync();

            return Ok(freelancers);
        }



        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> GetMyProfile()
        {
            var userIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId))
            {
                return Unauthorized();
            }
            
            var user = await _db.Users.FindAsync(userId);
            if (user == null) return NotFound();
            
            return Ok(new {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role,
                Skills = user.Skills,
                Category = user.Category
            });
        }

        [Authorize] // Any logged-in user can update their own profile
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile(UpdateProfileDto dto)
        {
            // 1. Get the current user's ID from their token
            var userId = int.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);

            // 2. Find the user in the database
            var user = await _db.Users.FindAsync(userId);
            if (user == null) return NotFound("User not found");

            // 3. Update the fields
            user.Name = dto.Name;
            user.Skills = dto.Skills;

            if (!string.IsNullOrEmpty(dto.Email))
            {
                user.Email = dto.Email;
            }

            // Safety check: Only freelancers should have a category
            if (user.Role == UserRole.Freelancer)
            {
                user.Category = dto.Category;
            }
            else
            {
                user.Category = null; // Ensure clients don't accidentally get categorized
            }

            // 4. Save changes
            await _db.SaveChangesAsync();

            return Ok("Profile updated successfully!");
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id}/toggle-status")]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();

            // Prevent Admins from banning themselves!
            if (user.Role == UserRole.Admin) return BadRequest("Administrator accounts cannot be deactivated.");

            // Flip the status
            user.Status = (user.Status == UserStatus.Active) ? UserStatus.Banned : UserStatus.Active;

            await _db.SaveChangesAsync();
            return Ok(new { newStatus = user.Status.ToString() });
        }

    }
}
