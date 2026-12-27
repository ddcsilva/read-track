using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ReadTrack.Service.Contracts;
using ReadTrack.Shared.DataTransferObjects;

namespace ReadTrack.Presentation.Controllers;

[ApiController]
[Route("api/authors")]
public sealed class AuthorsController(IAuthorService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<List<AuthorDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [EndpointSummary("Lista autores por nome")]
    public Task<List<AuthorDto>> List([FromQuery] PageQuery pagination, CancellationToken ct) =>
        service.ListAsync(pagination, ct);

    [HttpGet("{id:guid}")]
    [ProducesResponseType<AuthorDto>(StatusCodes.Status200OK)]
    [EndpointSummary("Consulta um autor pelo ID")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<AuthorDto> Get(Guid id, CancellationToken ct) => service.GetAsync(id, ct);

    [HttpPost]
    [EndpointSummary("Cadastra um autor")]
    [ProducesResponseType<AuthorDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(AuthorRequest request, CancellationToken ct)
    {
        var item = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { item.Id }, item);
    }

    [HttpPut("{id:guid}")]
    [EndpointSummary("Atualiza um autor")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, AuthorRequest request, CancellationToken ct)
    {
        await service.UpdateAsync(id, request, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [EndpointSummary("Exclui um autor sem livros")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return NoContent();
    }
}
