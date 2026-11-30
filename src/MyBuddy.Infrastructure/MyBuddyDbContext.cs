using Microsoft.EntityFrameworkCore;

namespace MyBuddy.Infrastructure;

public sealed class MyBuddyDbContext(DbContextOptions<MyBuddyDbContext> options) : DbContext(options);
