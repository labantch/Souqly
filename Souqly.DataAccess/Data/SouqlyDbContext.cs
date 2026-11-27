using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Souqly.DataAccess.Entities.Identity;

namespace Souqly.DataAccess.Data;

public class SouqlyDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
}
