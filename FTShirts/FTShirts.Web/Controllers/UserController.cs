using FTShirts.Web.Models.UserModels.UserRequest;
using FTShirts.Web.Models.UserModels.UserResponses;
using FTShirts.Web.Monitoring;
using FTShirts.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace FTShirts.Web.Controllers
{
    [ApiController]
    [Route("api/user")]
    [Produces("application/json")]
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly FTShirtsMetrics _metrics;

        public UserController(IUserService userService, FTShirtsMetrics metrics)
        {
            _userService = userService;
            _metrics = metrics;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LogRegRequest request)
        {
            bool loginSuccess = await _userService.ValidateLoginAsync(request);
            _metrics.RecordLogin(loginSuccess);

            if (loginSuccess)
            {
                var cookieOptions = new CookieOptions
                {
                    HttpOnly = false,
                    Secure = false,
                    SameSite = SameSiteMode.Lax,
                    Path = "/"
                };

                Response.Cookies.Append("UserLogged", request.Username, cookieOptions);
                await _userService.EnsureUserActiveAsync(request.Username);
                _metrics.SetActiveUsers(_userService.GetActiveUsersCount());
                return Ok();
            }

            return Unauthorized();
        }

        [HttpDelete("logout")]
        public IActionResult Logout()
        {
            _userService.LogOutUpdate(Request.Cookies["UserLogged"] ?? string.Empty);
            _metrics.SetActiveUsers(_userService.GetActiveUsersCount());
            Response.Cookies.Delete("UserLogged");
            return Ok();
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] LogRegRequest newRequest)
        {
            bool success = await _userService.RegisterUserAsync(newRequest);
            _metrics.RecordRegistration(success);

            if (!success)
            {
                return Conflict(new { message = $"Existing user with '{newRequest.Username}' username taken." });
            }

            return Ok();
        }

        [HttpGet("active-count")]
        public IActionResult GetActiveCount()
        {
            return Ok(new { activeUsers = _userService.GetActiveUsersCount() });
        }

        [HttpGet("profile")]
        public async Task<IActionResult> Profile()
        {
            var loggedUser = Request.Cookies["UserLogged"];
            if (string.IsNullOrEmpty(loggedUser))
            {
                return Unauthorized(new { message = "User is not logged in." });
            }

            var profile = await _userService.GetProfileAsync(loggedUser);
            if (profile == null)
            {
                Response.Cookies.Delete("UserLogged", new CookieOptions { Path = "/" });
                return NotFound(new { message = "User not found." });
            }

            return Ok(profile);
        }

        [HttpPost("changeCredentials")]
        public async Task<IActionResult> ChangeCredentials([FromBody] LogChangeCredentials? newRequest)
        {
            if (newRequest is null)
            {
                return BadRequest(new { message = "Request body cannot be empty." });
            }
            bool success = await _userService.ChangePasswordAsync(newRequest.currentUsername, newRequest.currentPassword, newRequest.newPassword);

            if (!success)
            {
                return Conflict(new
                {
                    message = $"Couldn't change the credentials of user '{newRequest.currentUsername}'. Try again"
                });
            }

            return Ok();
        }
    }
}