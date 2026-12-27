using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using ReadTrack.Repository;

namespace ReadTrack.Api.ContextFactory;

// The migration history belongs to SQL Server. SQLite is only used for local demos.
public sealed class RepositoryContextFactory : IDesignTimeDbContextFactory<RepositoryContext>
{
    public RepositoryContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<RepositoryContext>()
            .UseSqlServer(Environment.GetEnvironmentVariable("ConnectionStrings__sqlConnection"));

        return new RepositoryContext(options.Options);
    }
}
