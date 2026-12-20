using FTShirts.Web.enums;

namespace FTShirts.Web.Models.CartModels
{
    // What the API sends for the cart (we no longer send the User, which had the password)
    public record CartLine(int ShirtId, string Team, Size Size, int? PNumber, string? PName, decimal Price);

    public record CartSummary(string? Username, List<CartLine> Items, decimal Total)
    {
        public static CartSummary Empty => new(null, new List<CartLine>(), 0m);

        public static CartSummary FromCart(string username, ShoppingCart cart) => new(
            username,
            cart.Items.Select(i => new CartLine(i.ShirtId, i.TShirt.Team, i.TShirt.Size, i.TShirt.PNumber,
                i.TShirt.PName, Math.Round(i.FinalPrice, 2))).ToList(),
            Math.Round(cart.GetTotalPrice(member: false), 2));
    }

    public record CheckoutResult(int ItemCount, decimal Total);

    public enum AddToCartResult { Added, UserNotFound, ShirtNotFound, ReservedByAnotherUser }
}
