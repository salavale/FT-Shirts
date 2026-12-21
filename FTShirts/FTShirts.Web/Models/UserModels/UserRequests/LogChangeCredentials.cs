using FTShirts.Web.Models.CatalogueModels;

namespace FTShirts.Web.Models.UserModels.UserRequest
{
    public record LogChangeCredentials(string currentUsername, string currentPassword, string newPassword);
}
