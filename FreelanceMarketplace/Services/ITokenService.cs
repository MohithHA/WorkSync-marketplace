using FreelanceMarketplace.Models;

namespace FreelanceMarketplace.Services
{
    public interface ITokenService
    {
        string CreateToken(User user);
    }
}
