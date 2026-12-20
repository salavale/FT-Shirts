using FTShirts.Web.Data;
using FTShirts.Web.enums;
using FTShirts.Web.Models.CartModels;
using FTShirts.Web.Models.CatalogueModels;
using FTShirts.Web.Models.UserModels;
using FTShirts.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace FTShirts.Tests.Unit
{
    public class CartServiceTests : IDisposable
    {
        private readonly FTShirtsContext _context;
        private readonly CartService _cartService;
        private readonly string _username = $"user-{Guid.NewGuid():N}";

        public CartServiceTests()
        {
            var options = new DbContextOptionsBuilder<FTShirtsContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new FTShirtsContext(options);
            var catalogueService = new CatalogueService(_context);
            _cartService = new CartService(catalogueService, _context);
        }

        [Fact]
        public async Task AddItemToCart_ExistingShirt_AddsItToTheUsersCart()
        {
            SeedUserWithCart(_username, "secret");
            SeedCatalogueItem(2, "Boca Juniors", 45m, Offer.Yes, 20);

            await _cartService.AddItemToCartAsync(_username, 2);

            var cart = await _cartService.GetCartForUserAsync(_username);
            Assert.Equal(_username, cart.Username);
            var item = Assert.Single(cart.Items);
            Assert.Equal(2, item.ShirtId);
        }

        [Fact]
        public async Task AddItemToCart_UnknownShirt_LeavesTheCartEmpty()
        {
            SeedUserWithCart(_username, "secret");

            await _cartService.AddItemToCartAsync(_username, 99);

            var cart = await _cartService.GetCartForUserAsync(_username);
            Assert.Empty(cart.Items);
        }

        [Fact]
        public async Task AddItemToCart_NoUsername_DoesNothing()
        {
            SeedCatalogueItem(2, "Boca Juniors", 45m, Offer.Yes, 20);

            await _cartService.AddItemToCartAsync("", 2);

            Assert.Null((await _cartService.GetCartForUserAsync("")).Username);
        }

        [Fact]
        public async Task GetCartForUser_UnknownUser_ReturnsEmptyCart()
        {
            var cart = await _cartService.GetCartForUserAsync(_username);

            Assert.Null(cart.Username);
            Assert.Empty(cart.Items);
        }

        private void SeedUserWithCart(string username, string password)
        {
            var user = new User(username, password)
            {
                ShoppingCart = new ShoppingCart { Username = username }
            };

            _context.Users.Add(user);
            _context.SaveChanges();
        }

        private void SeedCatalogueItem(int id, string team, decimal price, Offer offer, int? discount)
        {
            var shirt = new Shirt(id, team, price, true, 10, "Maradona", Size.M);
            var item = new CatalogueItem(shirt, offer, discount);

            _context.Add(shirt);
            _context.Add(item);
            _context.SaveChanges();
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }
}