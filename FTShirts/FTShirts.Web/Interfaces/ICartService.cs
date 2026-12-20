using FTShirts.Web.Models.CartModels;

namespace FTShirts.Web.Services
{
    public interface ICartService
    {
        Task<CartSummary> GetCartForUserAsync(string username);
        Task<AddToCartResult> AddItemToCartAsync(string username, int shirtId);
        Task<bool> RemoveItemFromCartAsync(string username, int shirtId);
        Task<CheckoutResult?> CheckoutAsync(string username);
    }
}