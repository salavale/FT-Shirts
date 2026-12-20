using FTShirts.Web.Models.CatalogueModels;

namespace FTShirts.Web.Models.CartModels
{
    public class ShoppingCart
    {
        public string Username { get; set; } = string.Empty;
        public List<CatalogueItem> Items { get; set; } = new List<CatalogueItem>();

        public void AddItem(CatalogueItem item)
        {
            Items.Add(item);
        }

        public bool RemoveItem(int shirtId)
        {
            var item = Items.FirstOrDefault(i => i.TShirt.Id == shirtId);
            return item != null && Items.Remove(item);
        }

        public decimal GetTotalPrice(bool member)
        {
            return Items.Sum(i => member ? i.MemberFinalPrice : i.FinalPrice);
        }

        public void Clear()
        {
            Items.Clear();
        }
    }
}