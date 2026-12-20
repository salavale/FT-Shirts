using FTShirts.Web.Models.CartModels;
using FTShirts.Web.Monitoring;
using FTShirts.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace FTShirts.Web.Controllers
{
    [ApiController]
    [Route("api/cart")]
    [Produces("application/json")]
    public class CartController : ControllerBase
    {
        private readonly ICartService _cartService;
        private readonly FTShirtsMetrics _metrics;

        public CartController(ICartService cartService, FTShirtsMetrics metrics)
        {
            _cartService = cartService;
            _metrics = metrics;
        }

        private string Username => Request.Cookies["UserLogged"] ?? string.Empty;

        [HttpGet]
        public async Task<ActionResult<CartSummary>> GetCart()
        {
            return Ok(await _cartService.GetCartForUserAsync(Username));
        }

        [HttpPost("add/{shirtId}")]
        public async Task<IActionResult> AddToCart(int shirtId)
        {
            var result = await _cartService.AddItemToCartAsync(Username, shirtId);

            if (result == AddToCartResult.Added)
            {
                _metrics.RecordCartItemAdded();
            }

            return result switch
            {
                AddToCartResult.Added => Ok(),
                AddToCartResult.UserNotFound => Unauthorized(new { message = "You must be logged in." }),
                AddToCartResult.ShirtNotFound => NotFound(new
                {
                    error = "CatalogueItemNotFound",
                    shirtId,
                    message = $"Couldn't find any item with ID: {shirtId}."
                }),
                _ => Conflict(new { message = "This shirt is already in another user's cart." })
            };
        }

        [HttpDelete("{shirtId}")]
        public async Task<IActionResult> RemoveFromCart(int shirtId)
        {
            if (string.IsNullOrEmpty(Username))
            {
                return Unauthorized(new { message = "You must be logged in." });
            }

            if (!await _cartService.RemoveItemFromCartAsync(Username, shirtId))
            {
                return NotFound(new { message = "That shirt is not in your cart." });
            }

            return Ok(await _cartService.GetCartForUserAsync(Username));
        }

        [HttpPost("checkout")]
        public async Task<IActionResult> Checkout()
        {
            var result = await _cartService.CheckoutAsync(Username);
            if (result == null)
            {
                return Unauthorized(new { message = "You must be logged in." });
            }

            if (result.ItemCount == 0)
            {
                return BadRequest(new { message = "Your cart is empty." });
            }

            return Ok(result);
        }
    }
}
