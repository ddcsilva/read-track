using System.Text.Json.Nodes;
using ReadTrack.Shared.DataTransferObjects;

namespace ReadTrack.Api.Extensions;

public static class OpenApiExtensions
{
    public static void AddCatalogDocumentation(this IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info.Title = "ReadTrack";
                document.Info.Description = "Catálogo de autores e livros. Consulte obras por autor, registre títulos e atualize o acervo.";
                return Task.CompletedTask;
            });

            options.AddSchemaTransformer((schema, context, _) =>
            {
                var type = context.JsonTypeInfo.Type;
                if (type == typeof(AuthorRequest) || type == typeof(AuthorDto))
                {
                    var author = new JsonObject
                    {
                        ["name"] = "George Orwell",
                        ["mainGenre"] = "Ficção",
                        ["writingStyle"] = "Narrativo"
                    };
                    if (type == typeof(AuthorDto))
                        author["id"] = "c9d4c053-49b6-410c-bc78-2d54a9991870";

                    schema.Examples = [author];
                }
                else if (type == typeof(BookRequest) || type == typeof(BookDto))
                {
                    var book = new JsonObject
                    {
                        ["title"] = "1984",
                        ["pageCount"] = 328,
                        ["genre"] = "Distopia",
                        ["authorId"] = "c9d4c053-49b6-410c-bc78-2d54a9991870"
                    };
                    if (type == typeof(BookDto))
                        book["id"] = "021ca3c1-0deb-4afd-ae94-2159a8479811";

                    schema.Examples = [book];
                }

                return Task.CompletedTask;
            });
        });
    }
}
