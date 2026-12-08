using AgendaNexus.Application.DTOs;
using AgendaNexus.Application.Features.Contacts.Commands.BulkOperations;
using AgendaNexus.Application.Features.Contacts.Commands.CreateContact;
using AgendaNexus.Application.Features.Contacts.Commands.StatusAndDelete;
using AgendaNexus.Application.Features.Contacts.Commands.UpdateContact;
using AgendaNexus.Application.Features.Contacts.Queries.ExportContacts;
using AgendaNexus.Application.Features.Contacts.Queries.GetAuditLogs;
using AgendaNexus.Application.Features.Contacts.Queries.GetContactById;
using AgendaNexus.Application.Features.Contacts.Queries.GetContactsPaged;
using AgendaNexus.Domain.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaNexus.API.Controllers;

[ApiController]
[Authorize]
[Route("api/contacts")]
[Produces("application/json")]
public sealed class ContactsController : ControllerBase
{
    private readonly ISender _sender;

    public ContactsController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Lista contatos de forma paginada com filtros opcionais de busca, status e ordenação (Query CQRS via Dapper).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ContactResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<ContactResponse>>> GetAll(
        [FromQuery] ContactQueryParameters parameters,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetContactsPagedQuery(parameters), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Obtém um contato pelo seu identificador único (Query CQRS via Dapper).
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ContactResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ContactResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var contact = await _sender.Send(new GetContactByIdQuery(id), cancellationToken);
        return Ok(contact);
    }

    /// <summary>
    /// Cria um novo contato após validar nome, e-mail, telefone brasileiro e unicidade (Command CQRS via EF Core).
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ContactResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContactResponse>> Create(
        [FromBody] CreateContactRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateContactCommand(request.Name, request.Email, request.Phone, request.HasWhatsApp);
        var created = await _sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>
    /// Atualiza os dados de um contato existente (Command CQRS via EF Core).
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
        var command = new UpdateContactCommand(id, request.Name, request.Email, request.Phone, request.IsActive, request.HasWhatsApp);
        var updated = await _sender.Send(command, cancellationToken);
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
        await _sender.Send(new ActivateContactCommand(id), cancellationToken);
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
        await _sender.Send(new DeactivateContactCommand(id), cancellationToken);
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
        var result = await _sender.Send(new BulkActivateContactsCommand(request.Ids), cancellationToken);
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
        var result = await _sender.Send(new BulkDeactivateContactsCommand(request.Ids), cancellationToken);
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
        var result = await _sender.Send(new BulkDeleteContactsCommand(request.Ids), cancellationToken);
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
        var file = await _sender.Send(new ExportContactsCsvQuery(parameters), cancellationToken);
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
        var file = await _sender.Send(new ExportContactsExcelQuery(parameters), cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    /// <summary>
    /// Lista os eventos recentes de auditoria processados de forma assíncrona via RabbitMQ.
    /// </summary>
    [HttpGet("audit")]
    [ProducesResponseType(typeof(IReadOnlyCollection<ContactAuditLogResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<ContactAuditLogResponse>>> GetAuditLogs(
        [FromQuery] int limit = 30,
        CancellationToken cancellationToken = default)
    {
        var logs = await _sender.Send(new GetContactAuditLogsQuery(limit), cancellationToken);
        return Ok(logs);
    }

    /// <summary>
    /// Remove um contato existente do banco de dados (Command CQRS via EF Core).
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _sender.Send(new DeleteContactCommand(id), cancellationToken);
        return NoContent();
    }
}
