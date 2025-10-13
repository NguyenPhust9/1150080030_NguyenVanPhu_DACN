using Microsoft.AspNetCore.Identity;

namespace Cosmetics.Models
{
    public class AppUserModel : IdentityUser
    {
        public string? Occupation { get ; set; } 
    }
}
