using FTShirts.Web.Models;
using FTShirts.Web.Models.CatalogueModels;
using FTShirts.Web.Models.CatalogueModels.CatalogueRequest;
using System.Collections.Generic;

namespace FTShirts.Web.Services
{
    public interface ICatalogueService
    {
        Task<List<CatalogueItem>> GetAllItemsAsync();

        Task<List<CatalogueItem>> SearchItemsAsync(string? team, bool? onlyOffer, IEnumerable<string>? tags, bool? memberLogged);

        Task<CatalogueItem> GetItemByIdAsync(int id);

        Task<CatalogueItem> AddItemAsync(AddShirtRequest request);
    }
}