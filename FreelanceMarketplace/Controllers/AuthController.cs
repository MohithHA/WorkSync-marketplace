using Microsoft.AspNetCore.Mvc;
using FreelanceMarketplace.Data;
using FreelanceMarketplace.Models;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace FreelanceMarketplace.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;

        public AuthController(AppDbContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto dto) // Changed to async Task
        {
            // Swapped FirstOrDefault for await FirstOrDefaultAsync
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);

            if (user == null)
                return Unauthorized("Invalid email");
            if (user.Status == UserStatus.Banned)
                return Unauthorized("This account has been banned by the administrator.");

            if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
                return Unauthorized("Invalid password");

            var token = GenerateToken(user);

            return Ok(new { token });
        }

        private string GenerateToken(User user)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Email),
                new Claim(ClaimTypes.Role, user.Role.ToString()),
                
            };

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_config["Jwt:Key"])
            );

            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                claims: claims,
                expires: DateTime.Now.AddHours(1),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }


        // hashing password
        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDto dto) // Changed to async Task
        {
            if (await _db.Users.AnyAsync(u => u.Email == dto.Email))
                return BadRequest("User already exists");
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);



            //prevents clients from entering skills ,only freelancer can add skills 
            if (dto.Role == UserRole.Client && !string.IsNullOrEmpty(dto.Skills))
            {
                return BadRequest("Clients do not need to list skills. Please remove the skills field.");

            }

            // this code  Force freelancers to have skills
            if (dto.Role == UserRole.Freelancer && string.IsNullOrEmpty(dto.Skills))
            {
                return BadRequest("Freelancers must provide at least one skill to register.");
            }


            //  Force Freelancers to pick a category
            if (dto.Role == UserRole.Freelancer && dto.Category == null)
            {
                return BadRequest("Freelancers must select a professional category (InformationTechnology or ProfessionalServices).");
            }
            //  Clear Category for Clients (they don't need one)
            if (dto.Role == UserRole.Client)
            {
                dto.Category = null;
            }


            var user = new User
            {
                Name = dto.Name,
                Email = dto.Email,
                Role = dto.Role,
                PasswordHash = passwordHash,
                Category = dto.Category,
                Skills = dto.Skills
                
            };
            _db.Users.Add(user);

            // Swapped SaveChanges for await SaveChangesAsync
            await _db.SaveChangesAsync();
            return Ok("User registered");
        }
    }
}