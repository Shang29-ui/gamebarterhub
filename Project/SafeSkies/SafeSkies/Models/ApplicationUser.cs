
using Microsoft.AspNetCore.Identity;

namespace SafeSkies.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string MobileNumber { get; set; } = string.Empty;
    }
}
