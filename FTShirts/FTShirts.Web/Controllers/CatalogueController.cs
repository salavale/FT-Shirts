using FTShirts.Web.Models.CatalogueModels;
using FTShirts.Web.Models.CatalogueModels.CatalogueRequest;
using FTShirts.Web.Exceptions;
using FTShirts.Web.Monitoring;
using FTShirts.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace FTShirts.Web.Controllers
{
    [ApiController]
    [Route("api/catalogue")]
    [Produces("application/json")]
    public class CatalogueController : ControllerBase
    {
        private readonly ICatalogueService _catalogueService;
        private readonly FTShirtsMetrics _metrics;

        public CatalogueController(ICatalogueService catalogueService, FTShirtsMetrics metrics)
        {
            _catalogueService = catalogueService;
            _metrics = metrics;
        }

        [HttpGet]
        public ActionResult<IEnumerable<CatalogueItem>> Index()
        {
            return Ok(_catalogueService.GetAllItemsAsync());
        }

        [HttpGet("search")]
        public ActionResult<IEnumerable<CatalogueItem>> Search([FromQuery] string? team, [FromQuery] bool? onlyOffer, [FromQuery] IEnumerable<string>? tags)
        {
            bool memberLogged = !string.IsNullOrEmpty(Request.Cookies["UserLogged"]);

            try
            {
                var results = _catalogueService.SearchItemsAsync(team, onlyOffer, tags, memberLogged);
                return Ok(results);
            }
            catch (InvalidTeamSearchException ex)
            {
                return BadRequest(new
                {
                    error = "InvalidTeamSearch",
                    team = ex.Team,
                    message = ex.Message
                });
            }
        }

        [HttpGet("{id}")]
        public ActionResult<CatalogueItem> GetById(int id)
        {
            try
            {
                var item = _catalogueService.GetItemByIdAsync(id);
                return Ok(item);
            }
            catch (ArgumentOutOfRangeException ex)
            {
                return BadRequest(new
                {
                    error = "InvalidShirtId",
                    shirtId = id,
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

        [HttpPost]
        public IActionResult AddItem([FromBody] AddShirtRequest request)
        {
            _catalogueService.AddItemAsync(request);
            _metrics.RecordShirtListed();
            return Ok();
        }
    }
}