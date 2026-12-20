using FTShirts.Web.Data;
using FTShirts.Web.enums;
using FTShirts.Web.Models;
using FTShirts.Web.Models.CatalogueModels;
using FTShirts.Web.Models.CatalogueModels.CatalogueRequest;
using FTShirts.Web.Exceptions;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;

namespace FTShirts.Web.Services
{
    public class CatalogueService : ICatalogueService
    {
        private readonly FTShirtsContext _context;

        public CatalogueService(FTShirtsContext context)
        {
            _context = context;
        }

        public Task<List<CatalogueItem>> GetAllItemsAsync()
        {
            return _context.CatalogueItems
                .Include(i => i.TShirt)
                .ToListAsync();
        }

        public Task<List<CatalogueItem>> SearchItemsAsync(string? team, bool? onlyOffer, IEnumerable<string>? tags, bool? memberLogged)
        {
            if (team != null && team.Trim().Length == 1)
            {
                throw new InvalidTeamSearchException(
                    team,
                    "Introduce at least 2 characters for the team name."
                );
            }

            bool isMember = memberLogged == true;

            var query = _context.CatalogueItems
                .Include(i => i.TShirt)
                .ToOptionalQuery()
                .WhereIf(!string.IsNullOrWhiteSpace(team), item => item.TShirt.Team.ToLower().Contains(team!.Trim().ToLower()))
                .WhereIf(onlyOffer == true, item => item.OfferType == Offer.Yes || (isMember && item.OfferType == Offer.MemberOnly));

            foreach (string tag in tags ?? Enumerable.Empty<string>())
            {
                query = query.WhereIf(!string.IsNullOrWhiteSpace(tag), item => item.Tags.Contains(tag));
            }

            return query.ToListAsync();
        }

        public async Task<CatalogueItem> GetItemByIdAsync(int id)
        {
            if (id <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(id), "Item ID must be greater than 0.");
            }
            var item = await _context.CatalogueItems
                .Include(i => i.TShirt)
                .FirstOrDefaultAsync(i => i.ShirtId == id);

            if (item == null)
            {
                throw new CatalogueItemNotFoundException(id);
            }

            return item;
        }

        public async Task<CatalogueItem> AddItemAsync(AddShirtRequest request)
        {
            // Validate the "Sell shirt" form before saving
            Shirt? shirt = request?.Shirt;
            if (shirt == null || string.IsNullOrWhiteSpace(shirt.Team) || shirt.Team.Trim().Length < 2)
                throw new InvalidShirtException("The team name must have at least 2 characters.");
            if (shirt.Price <= 0 || shirt.Price > 10000)
                throw new InvalidShirtException("The price must be greater than 0 and at most 10000.");
            if (shirt.PNumber is < 0 or > 99)
                throw new InvalidShirtException("The player number must be between 0 and 99.");

            int maxId = await _context.Shirts.AnyAsync() ? await _context.Shirts.MaxAsync(s => s.Id) : 0;
            int newId = maxId + 1;

            Shirt finalShirt = shirt with { Id = newId, IsSecondHand = true };

            var newItem = new CatalogueItem(shirt: finalShirt, offerType: Offer.No, tags: request!.Tags)
            {
                ShirtId = newId
            };

            _context.Shirts.Add(finalShirt);
            _context.CatalogueItems.Add(newItem);
            await _context.SaveChangesAsync();
            return newItem;
        }
    }
}