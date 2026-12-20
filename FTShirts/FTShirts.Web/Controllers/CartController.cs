using FTShirts.Web.Exceptions;
using FTShirts.Web.Models.UserModels;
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

        [HttpGet]
        public ActionResult<User> GetCart()
        {
            string? username = Request.Cookies["UserLogged"];
            return Ok(_cartService.GetCartForUserAsync(username ?? string.Empty));
        }

        [HttpPost("add/{shirtId}")]
        public IActionResult AddToCart(int shirtId)
        {
            string? username = Request.Cookies["UserLogged"];

            try
            {
                _cartService.AddItemToCartAsync(username ?? string.Empty, shirtId);

                if (!string.IsNullOrEmpty(username))
                {
                    _metrics.RecordCartItemAdded();
                }

                return Ok();
            }
            catch (ArgumentOutOfRangeException ex)
            {
                return BadRequest(new
                {
                    error = "InvalidShirtId",
                    shirtId,
                    message = ex.Message
                });
            }
            catch (CatalogueItemNotFoundException ex)
            {
                return NotFound(new
                {
                    error = "CatalogueItemNotFound",
                    shirtId = ex.ShirtId,
                    message = ex.Message
                });
            }
        }
    }
}