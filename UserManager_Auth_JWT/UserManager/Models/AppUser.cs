using Microsoft.AspNetCore.Identity;

namespace UserManager.Models;

// Identity account. The old User entity remains the profile/CRUD record.
public class AppUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;
    public DateTime RegistrationAt { get; set; } = DateTime.UtcNow;
}
