using FTShirts.Web.Models.UserModels.UserRequest;
using FTShirts.Web.Models.UserModels.UserResponses;
namespace FTShirts.Web.Services
{
    public interface IUserService
    {
        Task<bool> ValidateLoginAsync(LogRegRequest request);
        Task<bool> RegisterUserAsync(LogRegRequest request);
        Task EnsureUserActiveAsync(string username);
        int GetActiveUsersCount();
        Task<UserProfileResponse?> GetProfileAsync(string username);
        void LogOutUpdate(string username);
    }
}