using FTShirts.Web.Data;
using FTShirts.Web.Exceptions;
using FTShirts.Web.Models.CartModels;
using FTShirts.Web.Models.CatalogueModels;
using FTShirts.Web.Models.UserModels;
using Microsoft.EntityFrameworkCore;

namespace FTShirts.Web.Services
{
    public class CartService : ICartService
    {
        private readonly ICatalogueService _catalogueService;
        private readonly FTShirtsContext _context;

        public CartService(ICatalogueService catalogueService, FTShirtsContext context)
        {
            _catalogueService = catalogueService;
            _context = context;
        }

        private async Task<User?> LoadUserAsync(string username)
        {
            if (string.IsNullOrEmpty(username))
            {
                return null;
            }

            var user = await _context.Users
                .Include(u => u.ShoppingCart)
                    .ThenInclude(c => c!.Items)
                        .ThenInclude(i => i.TShirt)
                .FirstOrDefaultAsync(u => u.Username == username);

            if (user != null)
            {
                user.ShoppingCart ??= new ShoppingCart { Username = username };
            }
            return user;
        }

        public async Task<CartSummary> GetCartForUserAsync(string username)
        {
            var user = await LoadUserAsync(username);
            return user == null ? CartSummary.Empty : CartSummary.FromCart(username, user.ShoppingCart);
        }

        public async Task<AddToCartResult> AddItemToCartAsync(string username, int shirtId)
        {
            var user = await LoadUserAsync(username);
            if (user == null)
            {
                return AddToCartResult.UserNotFound;
            }

            CatalogueItem itemToAdd;
            try
            {
                itemToAdd = await _catalogueService.GetItemByIdAsync(shirtId);
            }
            catch (Exception ex) when (ex is CatalogueItemNotFoundException or ArgumentOutOfRangeException)
            {
                return AddToCartResult.ShirtNotFound;
            }

            // A catalogue item can only be in one cart: don't take it from another user's cart
            bool reserved = await _context.Set<ShoppingCart>()
                .AnyAsync(c => c.Username != username && c.Items.Any(i => i.ShirtId == shirtId));
            if (reserved)
            {
                return AddToCartResult.ReservedByAnotherUser;
            }

            user.ShoppingCart.AddItem(itemToAdd);
            await _context.SaveChangesAsync();
            return AddToCartResult.Added;
        }

        public async Task<bool> RemoveItemFromCartAsync(string username, int shirtId)
        {
            var user = await LoadUserAsync(username);
            if (user == null || !user.ShoppingCart.RemoveItem(shirtId))
            {
                return false;
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<CheckoutResult?> CheckoutAsync(string username)
        {
            var user = await LoadUserAsync(username);
            if (user == null)
            {
                return null;
            }

            var result = new CheckoutResult(user.ShoppingCart.Items.Count, CartSummary.FromCart(username, user.ShoppingCart).Total);
            user.ShoppingCart.Clear();
            await _context.SaveChangesAsync();
            return result;
        }
    }
}
