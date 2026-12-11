using System.Security.Claims;
using BuildingBlocks.Auth;
using Employees.Application.Common;
using Employees.Application.Documents;
using Employees.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static Employees.Api.Common.StatusCodeMapper;

namespace Employees.Api.Controllers;

// Files of one employee: api/employees/{employeeId}/documents
[ApiController]
[Authorize]
[Route("api/employees/{employeeId:guid}/documents")]
public class DocumentsController(ISender sender) : ControllerBase
{
    private DocumentCaller Caller => new(
        Guid.TryParse(User.FindFirstValue(HrClaims.EmployeeId), out var id) ? id : null,
        User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email") ?? "unknown",
        User.IsInRole(Roles.Admin));

    [HttpGet]
    public async Task<IActionResult> List(Guid employeeId, CancellationToken ct)
    {
        var result = await sender.Send(new GetDocumentsQuery(Caller, employeeId), ct);
        return result.Status == OperationStatus.Success ? Ok(result.Value) : Problem(statusCode: ToStatusCode(result.Status), detail: result.Error);
    }

    // multipart/form-data: "file" + "category". The request may be a bit bigger than the file (form overhead).
    [HttpPost]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Upload(Guid employeeId, IFormFile file, [FromForm] DocumentCategory category, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        var result = await sender.Send(new UploadDocumentCommand(Caller, employeeId, category, file.FileName, file.Length, stream), ct);
        return result.Status == OperationStatus.Success
            ? Created($"/api/employees/{employeeId}/documents/{result.Value!.Id}", result.Value)
            : Problem(statusCode: ToStatusCode(result.Status), detail: result.Error);
    }

    [HttpGet("{documentId:guid}")]
    public async Task<IActionResult> Download(Guid employeeId, Guid documentId, CancellationToken ct)
    {
        var result = await sender.Send(new DownloadDocumentQuery(Caller, employeeId, documentId), ct);
        if (result.Status != OperationStatus.Success)
            return Problem(statusCode: ToStatusCode(result.Status), detail: result.Error);

        // "attachment" = the browser downloads it, never shows/runs it inside our site.
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(result.Value!.Content, result.Value.ContentType, result.Value.FileName);
    }

    [HttpDelete("{documentId:guid}")]
    public async Task<IActionResult> Delete(Guid employeeId, Guid documentId, CancellationToken ct)
    {
        var result = await sender.Send(new DeleteDocumentCommand(Caller, employeeId, documentId), ct);
        return result.Status == OperationStatus.Success ? NoContent() : Problem(statusCode: ToStatusCode(result.Status), detail: result.Error);
    }
}
