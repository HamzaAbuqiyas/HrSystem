using System.Net.Mail;
using System.Security.Claims;
using BuildingBlocks.Auth;
using BuildingBlocks.ReferenceData;
using BuildingBlocks.Messaging.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Recruitment.Api.Clients;
using Recruitment.Api.Data;
using Recruitment.Api.Models;
using Refit;

namespace Recruitment.Api.Endpoints;

public record CreateJobRequest(string Title, Guid DepartmentId, string DepartmentName, string Location, string EmploymentType,
    string Description, decimal? SalaryMin, decimal? SalaryMax);
public record ApplyRequest(string FullName, string Email, string? Phone, string? CoverLetter);
public record MoveStageRequest(CandidateStage Stage, int? Rating, string? Notes);
public record HireRequest(DateOnly HireDate, decimal MonthlySalary, Guid? ManagerId);

public record PublicJob(Guid Id, string Title, string DepartmentName, string Location, string EmploymentType, string Description,
    decimal? SalaryMin, decimal? SalaryMax, DateTime CreatedAtUtc);
public record JobSummary(Guid Id, string Title, Guid DepartmentId, string DepartmentName, string Location, string EmploymentType,
    string Description, decimal? SalaryMin, decimal? SalaryMax, JobStatus Status, DateTime CreatedAtUtc, Dictionary<string, int> Pipeline);
public record CandidateDto(Guid Id, Guid JobOpeningId, string FullName, string Email, string? Phone, string? CoverLetter, CandidateStage Stage,
    int? Rating, string? Notes, DateTime AppliedAtUtc, DateTime StageChangedAtUtc, Guid? HiredEmployeeId);

public static class RecruitmentEndpoints
{
    public static void MapRecruitmentEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/recruitment");

        // ---------- PUBLIC careers page (no login: candidates are not users) ----------
        api.MapGet("/jobs/public", async (RecruitmentContext db, CancellationToken ct) =>
            Results.Ok(await db.Jobs.AsNoTracking().Where(j => j.Status == JobStatus.Open).OrderByDescending(j => j.CreatedAtUtc)
                .Select(j => new PublicJob(j.Id, j.Title, j.DepartmentName, j.Location, j.EmploymentType, j.Description, j.SalaryMin, j.SalaryMax, j.CreatedAtUtc))
                .ToListAsync(ct))).AllowAnonymous();

        api.MapPost("/jobs/{id:guid}/apply", async (Guid id, ApplyRequest request, RecruitmentContext db, IPublishEndpoint publish, CancellationToken ct) =>
        {
            var errors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Length > 150) errors["fullName"] = ["Your name is required (150 characters max)."];
            if (!MailAddress.TryCreate(request.Email?.Trim(), out _) || request.Email!.Length > 256) errors["email"] = ["A valid email is required."];
            if (request.CoverLetter?.Length > 4000) errors["coverLetter"] = ["4000 characters max."];
            if (request.Phone?.Length > 30) errors["phone"] = ["30 characters max."];
            if (errors.Count > 0) return Results.ValidationProblem(errors);

            var job = await db.Jobs.FirstOrDefaultAsync(j => j.Id == id && j.Status == JobStatus.Open, ct);
            if (job is null) return Results.NotFound("This job is not open.");

            var email = request.Email!.Trim().ToLowerInvariant();
            if (await db.Candidates.AnyAsync(c => c.JobOpeningId == id && c.Email == email, ct))
                return Results.Conflict("You already applied for this job.");

            var now = DateTime.UtcNow;
            var candidate = new Candidate
            {
                Id = Guid.NewGuid(), JobOpeningId = id, FullName = request.FullName.Trim(), Email = email, Phone = request.Phone?.Trim(),
                CoverLetter = request.CoverLetter?.Trim(), AppliedAtUtc = now, StageChangedAtUtc = now
            };
            db.Candidates.Add(candidate);
            await publish.Publish(new CandidateAppliedIntegrationEvent(candidate.Id, candidate.FullName, candidate.Email, job.Title), ct); // outbox
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/recruitment/candidates/{candidate.Id}", new { candidate.Id });
        }).AllowAnonymous();

        // ---------- Internal: HR and managers ----------
        api.MapGet("/jobs", async (RecruitmentContext db, CancellationToken ct) =>
        {
            var jobs = await db.Jobs.AsNoTracking().Include(j => j.Candidates).OrderByDescending(j => j.CreatedAtUtc).ToListAsync(ct);
            return Results.Ok(jobs.Select(j => new JobSummary(j.Id, j.Title, j.DepartmentId, j.DepartmentName, j.Location, j.EmploymentType,
                j.Description, j.SalaryMin, j.SalaryMax, j.Status, j.CreatedAtUtc,
                Enum.GetValues<CandidateStage>().ToDictionary(s => s.ToString(), s => j.Candidates.Count(c => c.Stage == s)))));
        }).RequireAuthorization(Policies.ManagerOrAdmin);

        api.MapPost("/jobs", async (CreateJobRequest r, ClaimsPrincipal user, RecruitmentContext db, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(r.Title) || r.Title.Length > 100 || r.DepartmentId == Guid.Empty || string.IsNullOrWhiteSpace(r.Location)
                || r.Description?.Length > 4000 || (r.SalaryMin > r.SalaryMax) || r.SalaryMin < 0)
                return Results.BadRequest("Title, department and location are required; the salary range must be valid.");
            if (!await db.IsActiveLookupAsync("EmploymentType", r.EmploymentType, ct)) return Results.BadRequest($"'{r.EmploymentType}' is not an employment type.");

            var job = new JobOpening
            {
                Id = Guid.NewGuid(), Title = r.Title.Trim(), DepartmentId = r.DepartmentId, DepartmentName = r.DepartmentName.Trim(),
                Location = r.Location.Trim(), EmploymentType = r.EmploymentType, Description = r.Description?.Trim() ?? "",
                SalaryMin = r.SalaryMin, SalaryMax = r.SalaryMax, CreatedAtUtc = DateTime.UtcNow, CreatedBy = user.Email()
            };
            db.Jobs.Add(job);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/recruitment/jobs/{job.Id}", new { job.Id });
        }).RequireAuthorization(Policies.AdminOnly);

        api.MapPost("/jobs/{id:guid}/close", async (Guid id, RecruitmentContext db, CancellationToken ct) =>
        {
            var job = await db.Jobs.FindAsync([id], ct);
            if (job is null) return Results.NotFound();
            job.Status = JobStatus.Closed;
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequireAuthorization(Policies.AdminOnly);

        api.MapGet("/jobs/{id:guid}/candidates", async (Guid id, RecruitmentContext db, CancellationToken ct) =>
            Results.Ok(await db.Candidates.AsNoTracking().Where(c => c.JobOpeningId == id).OrderBy(c => c.AppliedAtUtc)
                .Select(c => new CandidateDto(c.Id, c.JobOpeningId, c.FullName, c.Email, c.Phone, c.CoverLetter, c.Stage, c.Rating, c.Notes,
                    c.AppliedAtUtc, c.StageChangedAtUtc, c.HiredEmployeeId))
                .ToListAsync(ct))).RequireAuthorization(Policies.ManagerOrAdmin);

        api.MapPost("/candidates/{id:guid}/stage", async (Guid id, MoveStageRequest r, RecruitmentContext db, CancellationToken ct) =>
        {
            var candidate = await db.Candidates.FindAsync([id], ct);
            if (candidate is null) return Results.NotFound();
            if (r.Rating is < 1 or > 5 || r.Notes?.Length > 2000) return Results.BadRequest("Rating 1-5, notes 2000 characters max.");
            if (candidate.Stage != r.Stage && candidate.CanMoveTo(r.Stage) is { } problem) return Results.Conflict(problem);

            if (candidate.Stage != r.Stage) { candidate.Stage = r.Stage; candidate.StageChangedAtUtc = DateTime.UtcNow; }
            candidate.Rating = r.Rating ?? candidate.Rating;
            candidate.Notes = r.Notes ?? candidate.Notes;
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequireAuthorization(Policies.ManagerOrAdmin);

        // Hire: the candidate becomes an EMPLOYEE (created in the Employees service through its API).
        api.MapPost("/candidates/{id:guid}/hire", async (Guid id, HireRequest r, RecruitmentContext db, IEmployeesApi employees, CancellationToken ct) =>
        {
            var candidate = await db.Candidates.Include(c => c.JobOpening).FirstOrDefaultAsync(c => c.Id == id, ct);
            if (candidate is null) return Results.NotFound();
            if (candidate.Stage != CandidateStage.Offer) return Results.Conflict("Only a candidate at the Offer stage can be hired.");

            var parts = candidate.FullName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
            try
            {
                var created = await employees.CreateEmployeeAsync(new NewEmployee(parts[0], parts.Length > 1 ? parts[1] : "-", candidate.Email,
                    r.HireDate, candidate.JobOpening!.DepartmentId, r.ManagerId, candidate.JobOpening.Title, r.MonthlySalary, candidate.Phone), ct);

                candidate.Stage = CandidateStage.Hired;
                candidate.StageChangedAtUtc = DateTime.UtcNow;
                candidate.HiredEmployeeId = created.Id;
                await db.SaveChangesAsync(ct);
                return Results.Ok(new { EmployeeId = created.Id });
            }
            catch (ApiException ex) when ((int)ex.StatusCode is 400 or 409)
            {
                // Employees said no (e.g. the email already exists): pass its reason on.
                return Results.Problem(ex.Content, statusCode: (int)ex.StatusCode);
            }
        }).RequireAuthorization(Policies.AdminOnly);
    }
}
