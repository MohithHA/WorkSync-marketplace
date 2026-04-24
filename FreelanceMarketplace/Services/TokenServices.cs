using FreelanceMarketplace.Models;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace FreelanceMarketplace.Services
{
    public class TokenService : ITokenService
    {
        private readonly IConfiguration _config;            //reads values from appsettings.json
        private readonly SymmetricSecurityKey _key;         //Jwt:Key" →  secret key

        public TokenService(IConfiguration config)
        {
            _config = config;
            _key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]));
        }

        public string CreateToken(User user)    //Takes a logged-in user and returns a JWT string
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Email),
                new Claim(ClaimTypes.Role, user.Role.ToString()),
            };

            var creds = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256Signature);    //HMAC SHA256 algorithm

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),   //User data (claims)
                Expires = DateTime.Now.AddHours(1),     // token valid for 2 hours 
                SigningCredentials = creds,             //security
                Issuer = _config["Jwt:Issuer"]          //who created the tokens
            };

            var tokenHandler = new JwtSecurityTokenHandler();        //Builds the token object
            var token = tokenHandler.CreateToken(tokenDescriptor);

            return tokenHandler.WriteToken(token);                   //convert to string //(token structure:) HEADER.PAYLOAD.SIGNATURE
        }
    }
}
 

/*
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": {
    "DefaultConnection": "Server=.\\SQLEXPRESS;Database=FreelanceDB;Trusted_Connection=True;TrustServerCertificate=True"
  },
  "Jwt": {
    "Key": "ThisIsMySuperSecretJwtKeyForFreelanceApp2026!@#$",
    "Issuer": "your_existing_jwt_issuer_here"
  },
  "Stripe": {
    "SecretKey": "sk_test_51RTyvMQsuevDK2DPmDzyAwhiK47GcxnIRuwxBHE06bI01Iz31pqo0GkWef4ughGvc7xxOM3WOwjhwebXNjmoyFMH00zriFlNb4"
  }
}
*/
