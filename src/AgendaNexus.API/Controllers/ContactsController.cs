using System.Security.Claims;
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
using AgendaNexus.Domain.Exceptions;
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

    private Guid GetCurrentUserId()
    {
        var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(idValue, out var userId) || userId == Guid.Empty)
        {
            throw new UnauthorizedException("Token de autenticação inválido.");
        }

        return userId;
    }

    /// <summary>
    /// Lista contatos do usuário autenticado de forma paginada (Query CQRS via Dapper).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ContactResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<ContactResponse>>> GetAll(
        [FromQuery] ContactQueryParameters parameters,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new GetContactsPagedQuery(GetCurrentUserId(), parameters), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Obtém um contato do usuário autenticado pelo identificador único (Query CQRS via Dapper).
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ContactResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ContactResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var contact = await _sender.Send(new GetContactByIdQuery(GetCurrentUserId(), id), cancellationToken);
        return Ok(contact);
    }

    /// <summary>
    /// Cria um novo contato na agenda do usuário autenticado (Command CQRS via EF Core).
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ContactResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContactResponse>> Create(
        [FromBody] CreateContactRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateContactCommand(
            GetCurrentUserId(),
            request.Name,
            request.Email,
            request.Phone,
            request.HasWhatsApp);

        var created = await _sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>
    /// Atualiza um contato do usuário autenticado (Command CQRS via EF Core).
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
        var command = new UpdateContactCommand(
            GetCurrentUserId(),
            id,
            request.Name,
            request.Email,
            request.Phone,
            request.IsActive,
            request.HasWhatsApp);

        var updated = await _sender.Send(command, cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// Ativa um contato do usuário autenticado (IsActive = true).
    /// </summary>
    [HttpPatch("{id:guid}/activate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken)
    {
        await _sender.Send(new ActivateContactCommand(GetCurrentUserId(), id), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Desativa um contato do usuário autenticado (IsActive = false).
    /// </summary>
    [HttpPatch("{id:guid}/deactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await _sender.Send(new DeactivateContactCommand(GetCurrentUserId(), id), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Ativa vários contatos do usuário autenticado em lote.
    /// </summary>
    [HttpPatch("bulk/activate")]
    [ProducesResponseType(typeof(BulkOperationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BulkOperationResponse>> BulkActivate(
        [FromBody] BulkContactsRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new BulkActivateContactsCommand(GetCurrentUserId(), request.Ids), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Desativa vários contatos do usuário autenticado em lote.
    /// </summary>
    [HttpPatch("bulk/deactivate")]
    [ProducesResponseType(typeof(BulkOperationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BulkOperationResponse>> BulkDeactivate(
        [FromBody] BulkContactsRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new BulkDeactivateContactsCommand(GetCurrentUserId(), request.Ids), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Exclui vários contatos do usuário autenticado em lote.
    /// </summary>
    [HttpPost("bulk/delete")]
    [ProducesResponseType(typeof(BulkOperationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BulkOperationResponse>> BulkDelete(
        [FromBody] BulkContactsRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new BulkDeleteContactsCommand(GetCurrentUserId(), request.Ids), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Exporta os contatos do usuário autenticado em formato CSV (UTF-8 com BOM).
    /// </summary>
    [HttpGet("export/csv")]
    [Produces("text/csv")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportCsv(
        [FromQuery] ContactQueryParameters parameters,
        CancellationToken cancellationToken)
    {
        var file = await _sender.Send(new ExportContactsCsvQuery(GetCurrentUserId(), parameters), cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    /// <summary>
    /// Exporta os contatos do usuário autenticado em planilha Excel (.xlsx).
    /// </summary>
    [HttpGet("export/excel")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportExcel(
        [FromQuery] ContactQueryParameters parameters,
        CancellationToken cancellationToken)
    {
        var file = await _sender.Send(new ExportContactsExcelQuery(GetCurrentUserId(), parameters), cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    /// <summary>
    /// Lista os eventos recentes de auditoria do usuário autenticado processados via RabbitMQ.
    /// </summary>
    [HttpGet("audit")]
    [ProducesResponseType(typeof(IReadOnlyCollection<ContactAuditLogResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<ContactAuditLogResponse>>> GetAuditLogs(
        [FromQuery] int limit = 30,
        CancellationToken cancellationToken = default)
    {
        var logs = await _sender.Send(new GetContactAuditLogsQuery(GetCurrentUserId(), limit), cancellationToken);
        return Ok(logs);
    }

    /// <summary>
    /// Remove um contato do usuário autenticado (Command CQRS via EF Core).
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _sender.Send(new DeleteContactCommand(GetCurrentUserId(), id), cancellationToken);
        return NoContent();
    }
}
