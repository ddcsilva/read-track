using Microsoft.EntityFrameworkCore;
using ReadTrack.Contracts;
using ReadTrack.Repository;
using ReadTrack.Service;
using ReadTrack.Service.Contracts;

namespace ReadTrack.Api.Extensions;

public static class ServiceExtensions
{
    public static void AddCatalog(this IServiceCollection services)
    {
        services.AddScoped<IAuthorRepository, AuthorRepository>();
        services.AddScoped<IBookRepository, BookRepository>();
        services.AddScoped<IAuthorService, AuthorService>();
        services.AddScoped<IBookService, BookService>();

        services.AddDbContext<RepositoryContext>((provider, options) =>
        {
            var config = provider.GetRequiredService<IConfiguration>();
            var sql = config.GetConnectionString("sqlConnection");
            if (!string.IsNullOrWhiteSpace(sql))
                options.UseSqlServer(sql);
            else if (provider.GetRequiredService<IHostEnvironment>().IsDevelopment())
                options.UseSqlite(config.GetConnectionString("sqlite"));
            else
                throw new InvalidOperationException("Configure ConnectionStrings__sqlConnection para o SQL Server.");
        });
    }
}
