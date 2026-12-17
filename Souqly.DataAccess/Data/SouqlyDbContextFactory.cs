using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Souqly.DataAccess.Data;
using Souqly.DataAccess.Hubs;

namespace Souqly.DataAccess.Data;

public class SouqlyDbContextFactory : IDesignTimeDbContextFactory<SouqlyDbContext>
{
    public SouqlyDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<SouqlyDbContext>();
        optionsBuilder.UseSqlServer("Server=.;Database=SouqlyDb;Trusted_Connection=True;TrustServerCertificate=True;");
        return new SouqlyDbContext(optionsBuilder.Options, new HubScope());
    }
}
