using FTShirts.Web.Data;
using FTShirts.Web.Models.CartModels;
using FTShirts.Web.Models.UserModels;
using FTShirts.Web.Models.UserModels.UserRequest;
using FTShirts.Web.Models.UserModels.UserResponses;
using Microsoft.EntityFrameworkCore;

namespace FTShirts.Web.Services
{
    public class UserService : IUserService
    {
        private readonly FTShirtsContext _context;
        private static readonly object _activeUsersLock = new object();
        private static readonly HashSet<string> _activeUsernames = new HashSet<string>();

        public UserService(FTShirtsContext context)
        {
            _context = context;
        }

        public async Task<bool> ValidateLoginAsync(LogRegRequest request)
        {
            return await _context.Users
                .AnyAsync(u => u.Username == request.Username && u.Password == request.Password);
        }

        public async Task<bool> RegisterUserAsync(LogRegRequest request)
        {
            if (await _context.Users.AnyAsync(u => u.Username == request.Username))
            {
                return false;
            }

            var newUser = new User(request.Username, request.Password)
            {
                ShoppingCart = new ShoppingCart { Username = request.Username }
            };

            _context.Users.Add(newUser);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task EnsureUserActiveAsync(string username)
        {
            if (string.IsNullOrEmpty(username))
            {
                return;
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user != null && await _context.Set<ShoppingCart>().AllAsync(c => c.Username != username))
            {
                _context.Set<ShoppingCart>().Add(new ShoppingCart { Username = username });
                await _context.SaveChangesAsync();
            }

            if (user != null)
            {
                lock (_activeUsersLock)
                {
                    _activeUsernames.Add(username);
                }
            }
        }

        public void LogOutUpdate(string username)
        {
            if (string.IsNullOrEmpty(username))
            {
                return;
            }

            lock (_activeUsersLock)
            {
                _activeUsernames.Remove(username);
            }
        }

        public int GetActiveUsersCount()
        {
            lock (_activeUsersLock)
            {
                return _activeUsernames.Count;
            }
        }

        public async Task<UserProfileResponse?> GetProfileAsync(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                return null;
            }

            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Username == username);

            if (user == null)
            {
                return null;
            }

            bool isMember = user is Member;
            return new UserProfileResponse(user.Username, isMember);
        }

        public async Task<bool> ChangeUsernameAsync(string currentUsername, string newUsername)
        {
            if (string.IsNullOrWhiteSpace(currentUsername) || string.IsNullOrWhiteSpace(newUsername))
                return false;

            newUsername = newUsername.Trim();
            if (newUsername.Length < 3) //min length of a username is 3 chars
                return false;

            bool exists = _context.Users.Any(u => u.Username == newUsername);
            if (exists) //dont let a username that already exists
                return false;

            var user = _context.Users
                .Include(u => u.ShoppingCart)
                .FirstOrDefault(u => u.Username == currentUsername);

            if (user == null)
                return false;

            user.Username = newUsername;

            if (user.ShoppingCart != null)
            {
                user.ShoppingCart.Username = newUsername;
            }

            _context.SaveChanges();
            return true;
        }

        public async Task<bool> ChangePasswordAsync(string username, string currentPassword, string newPassword)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(newPassword))
                return false;

            if (newPassword.Length < 4)
                return false;

            var user = _context.Users.FirstOrDefault(u => u.Username == username);
            if (user == null)
                return false;

            if (user.Password != currentPassword)
                return false;

            user.Password = newPassword;
            _context.SaveChanges();
            return true;
        }
    }
}