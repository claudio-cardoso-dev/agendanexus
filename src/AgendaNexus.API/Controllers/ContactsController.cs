using AgendaNexus.Application.DTOs;
using AgendaNexus.Application.Services;
using AgendaNexus.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace AgendaNexus.API.Controllers;

[ApiController]
[Route("api/contacts")]
[Produces("application/json")]
public sealed class ContactsController : ControllerBase
{
    private readonly IContactService _contactService;

    public ContactsController(IContactService contactService)
    {
        _contactService = contactService;
    }

    /// <summary>
    /// Lista contatos de forma paginada com filtros opcionais de busca, status e ordenação (leitura via Dapper).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ContactResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<ContactResponse>>> GetAll(
        [FromQuery] ContactQueryParameters parameters,
        CancellationToken cancellationToken)
    {
        var result = await _contactService.GetPagedAsync(parameters, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Obtém um contato pelo seu identificador único (leitura via Dapper).
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ContactResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ContactResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var contact = await _contactService.GetByIdAsync(id, cancellationToken);
        return Ok(contact);
    }

    /// <summary>
    /// Cria um novo contato após validar nome, e-mail, telefone brasileiro e unicidade (escrita via EF Core).
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ContactResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContactResponse>> Create(
        [FromBody] CreateContactRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _contactService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>
    /// Atualiza os dados de um contato existente (escrita via EF Core).
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ContactResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContactResponse>> Update(
        Guid id,
        [FromBody] UpdateContactRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _contactService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// Ativa um contato existente (IsActive = true).
    /// </summary>
    [HttpPatch("{id:guid}/activate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await _contactService.ActivateAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Desativa um contato existente (IsActive = false).
    /// </summary>
    [HttpPatch("{id:guid}/deactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await _contactService.DeactivateAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Ativa vários contatos em lote (IsActive = true).
    /// </summary>
    [HttpPatch("bulk/activate")]
    [ProducesResponseType(typeof(BulkOperationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BulkOperationResponse>> BulkActivate(
        [FromBody] BulkContactsRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _contactService.BulkActivateAsync(request, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Desativa vários contatos em lote (IsActive = false).
    /// </summary>
    [HttpPatch("bulk/deactivate")]
    [ProducesResponseType(typeof(BulkOperationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BulkOperationResponse>> BulkDeactivate(
        [FromBody] BulkContactsRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _contactService.BulkDeactivateAsync(request, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Exclui vários contatos em lote do banco de dados.
    /// </summary>
    [HttpPost("bulk/delete")]
    [ProducesResponseType(typeof(BulkOperationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BulkOperationResponse>> BulkDelete(
        [FromBody] BulkContactsRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _contactService.BulkDeleteAsync(request, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Exporta os contatos filtrados em formato CSV (UTF-8 com BOM, compatível com Excel).
    /// </summary>
    [HttpGet("export/csv")]
    [Produces("text/csv")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportCsv(
        [FromQuery] ContactQueryParameters parameters,
        CancellationToken cancellationToken)
    {
        var file = await _contactService.ExportToCsvAsync(parameters, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    /// <summary>
    /// Exporta os contatos filtrados em planilha Excel (.xlsx).
    /// </summary>
    [HttpGet("export/excel")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportExcel(
        [FromQuery] ContactQueryParameters parameters,
        CancellationToken cancellationToken)
    {
        var file = await _contactService.ExportToExcelAsync(parameters, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    /// <summary>
    /// Remove um contato existente do banco de dados (escrita via EF Core).
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _contactService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
