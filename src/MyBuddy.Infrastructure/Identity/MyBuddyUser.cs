using Microsoft.AspNetCore.Identity;

namespace MyBuddy.Infrastructure.Identity;

public sealed class MyBuddyUser : IdentityUser<Guid>
{
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
}
