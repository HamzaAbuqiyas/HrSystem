using System.Security.Claims;
using BuildingBlocks.Auth;
using Employees.Application.Common;
using Employees.Application.Reviews;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static Employees.Api.Common.StatusCodeMapper;

namespace Employees.Api.Controllers;

public record StartReviewRequest(Guid EmployeeId, int Year, int Quarter);
public record WriteReviewRequest(int? Rating, string? Strengths, string? Improvements, string? Goals);
public record AcknowledgeReviewRequest(string? Comment);

// Performance reviews. Who may do what is decided in the Application layer (ReviewAccess), not here:
// the controller only says WHO is calling.
[ApiController]
[Authorize]
[Route("api/reviews")]
public class ReviewsController(ISender sender) : ControllerBase
{
    private ReviewCaller Caller => new(
        Guid.TryParse(User.FindFirstValue(HrClaims.EmployeeId), out var id) ? id : null,
        User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email") ?? "unknown",
        User.IsInRole(Roles.Admin));

    // GET api/reviews/mine   -> my reviews (submitted ones)
    [HttpGet("mine")]
    public async Task<IActionResult> Mine(CancellationToken ct) => Ok(await sender.Send(new GetReviewsQuery(Caller, ReviewScope.Mine), ct));

    // GET api/reviews/team   -> reviews of my direct reports (admin: everybody)
    [HttpGet("team")]
    public async Task<IActionResult> Team(CancellationToken ct) => Ok(await sender.Send(new GetReviewsQuery(Caller, ReviewScope.Team), ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetReviewByIdQuery(Caller, id), ct);
        return result.Status == OperationStatus.Success ? Ok(result.Value) : Problem(statusCode: ToStatusCode(result.Status), detail: result.Error);
    }

    [HttpPost]
    public async Task<IActionResult> Start(StartReviewRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new StartReviewCommand(Caller, request.EmployeeId, request.Year, request.Quarter), ct);
        return result.Status == OperationStatus.Success
            ? CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value)
            : Problem(statusCode: ToStatusCode(result.Status), detail: result.Error);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Write(Guid id, WriteReviewRequest request, CancellationToken ct) =>
        ToActionResult(await sender.Send(new WriteReviewCommand(Caller, id, request.Rating, request.Strengths, request.Improvements, request.Goals), ct));

    [HttpPost("{id:guid}/submit")]
    public async Task<IActionResult> Submit(Guid id, CancellationToken ct) =>
        ToActionResult(await sender.Send(new SubmitReviewCommand(Caller, id), ct));

    [HttpPost("{id:guid}/acknowledge")]
    public async Task<IActionResult> Acknowledge(Guid id, AcknowledgeReviewRequest request, CancellationToken ct) =>
        ToActionResult(await sender.Send(new AcknowledgeReviewCommand(Caller, id, request.Comment), ct));

    private IActionResult ToActionResult(OperationResult result) =>
        result.Status == OperationStatus.Success ? NoContent() : Problem(statusCode: ToStatusCode(result.Status), detail: result.Error);
}
