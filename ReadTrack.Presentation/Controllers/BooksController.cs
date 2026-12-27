using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ReadTrack.Service.Contracts;
using ReadTrack.Shared.DataTransferObjects;

namespace ReadTrack.Presentation.Controllers;

[ApiController]
[Route("api/books")]
public sealed class BooksController(IBookService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<BookDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [EndpointSummary("Lista livros por título, com filtro opcional por autor")]
    public Task<List<BookDto>> List([FromQuery] Guid? authorId, [FromQuery] PageQuery pagination, CancellationToken ct) =>
        service.ListAsync(authorId, pagination, ct);

    [HttpGet("{id:guid}")]
    [ProducesResponseType<BookDto>(StatusCodes.Status200OK)]
    [EndpointSummary("Consulta um livro pelo ID")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<BookDto> Get(Guid id, CancellationToken ct) => service.GetAsync(id, ct);

    [HttpPost]
    [EndpointSummary("Cadastra um livro")]
    [ProducesResponseType<BookDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create(BookRequest request, CancellationToken ct)
    {
        var item = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { item.Id }, item);
    }

    [HttpPut("{id:guid}")]
    [EndpointSummary("Atualiza um livro")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, BookRequest request, CancellationToken ct)
    {
        await service.UpdateAsync(id, request, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [EndpointSummary("Exclui um livro")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return NoContent();
    }
}
