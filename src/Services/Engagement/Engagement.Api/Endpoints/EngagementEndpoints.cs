using System.Security.Claims;
using BuildingBlocks.Auth;
using BuildingBlocks.ReferenceData;
using BuildingBlocks.Messaging.Events;
using Engagement.Api.Data;
using Engagement.Api.Models;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Engagement.Api.Endpoints;

public record AnnouncementRequest(string Title, string Body, string Category, bool Pinned);
public record SurveyRequest(string Question, SurveyKind Kind, int OpenDays);
public record AnswerRequest(int Score, string? Comment);
public record SurveyDto(Guid Id, string Question, SurveyKind Kind, int MinScore, int MaxScore, DateOnly ClosesOn, bool IsOpen, bool Answered, int Responses);

public static class EngagementEndpoints
{
    public static void MapEngagementEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/engagement");

        // ---------- Announcements ----------
        api.MapGet("/announcements", async (int? take, EngagementContext db, CancellationToken ct) =>
            Results.Ok(await db.Announcements.AsNoTracking().OrderByDescending(a => a.Pinned).ThenByDescending(a => a.PublishedAtUtc)
                .Take(Math.Clamp(take ?? 20, 1, 100)).ToListAsync(ct)));

        api.MapPost("/announcements", async (AnnouncementRequest r, ClaimsPrincipal user, EngagementContext db, IPublishEndpoint publish, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(r.Title) || r.Title.Length > 200 || string.IsNullOrWhiteSpace(r.Body) || r.Body.Length > 4000)
                return Results.BadRequest("A title (200 max) and a text (4000 max) are required.");
            if (!await db.IsActiveLookupAsync("AnnouncementCategory", r.Category, ct)) return Results.BadRequest($"'{r.Category}' is not an announcement category.");
            var a = new Announcement { Id = Guid.NewGuid(), Title = r.Title.Trim(), Body = r.Body.Trim(), Category = r.Category, Pinned = r.Pinned, Author = user.Email(), PublishedAtUtc = DateTime.UtcNow };
            db.Announcements.Add(a);
            await publish.Publish(new AnnouncementPublishedIntegrationEvent(a.Id, a.Title, a.Category.ToString()), ct);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/engagement/announcements/{a.Id}", a);
        }).RequireAuthorization(Policies.AdminOnly);

        api.MapDelete("/announcements/{id:guid}", async (Guid id, EngagementContext db, CancellationToken ct) =>
            await db.Announcements.Where(a => a.Id == id).ExecuteDeleteAsync(ct) == 0 ? Results.NotFound() : Results.NoContent())
            .RequireAuthorization(Policies.AdminOnly);

        // ---------- Pulse surveys ----------
        api.MapGet("/surveys", async (ClaimsPrincipal user, EngagementContext db, CancellationToken ct) =>
        {
            var me = user.EmployeeId();
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var surveys = await db.Surveys.AsNoTracking().OrderByDescending(s => s.CreatedAtUtc).Take(20).ToListAsync(ct);
            var ids = surveys.Select(s => s.Id).ToList();
            var answered = me is null ? [] : await db.Participations.Where(p => p.EmployeeId == me && ids.Contains(p.SurveyId)).Select(p => p.SurveyId).ToListAsync(ct);
            var counts = await db.Responses.Where(r => ids.Contains(r.SurveyId)).GroupBy(r => r.SurveyId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
            return Results.Ok(surveys.Select(s => new SurveyDto(s.Id, s.Question, s.Kind, s.MinScore, s.MaxScore, s.ClosesOn, !s.Closed && s.ClosesOn >= today,
                answered.Contains(s.Id), counts.GetValueOrDefault(s.Id))));
        });

        api.MapPost("/surveys", async (SurveyRequest r, EngagementContext db, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(r.Question) || r.Question.Length > 300 || r.OpenDays is < 1 or > 60)
                return Results.BadRequest("A question (300 max) and 1-60 open days are required.");
            var s = new Survey { Id = Guid.NewGuid(), Question = r.Question.Trim(), Kind = r.Kind, CreatedAtUtc = DateTime.UtcNow,
                ClosesOn = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(r.OpenDays) };
            db.Surveys.Add(s);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/engagement/surveys/{s.Id}", new { s.Id });
        }).RequireAuthorization(Policies.AdminOnly);

        api.MapPost("/surveys/{id:guid}/close", async (Guid id, EngagementContext db, CancellationToken ct) =>
            await db.Surveys.Where(s => s.Id == id).ExecuteUpdateAsync(x => x.SetProperty(s => s.Closed, true), ct) == 0 ? Results.NotFound() : Results.NoContent())
            .RequireAuthorization(Policies.AdminOnly);

        api.MapPost("/surveys/{id:guid}/answer", async (Guid id, AnswerRequest r, ClaimsPrincipal user, EngagementContext db, CancellationToken ct) =>
        {
            if (user.EmployeeId() is not { } me) return Results.Problem("Only employees can answer.", statusCode: 403);
            var survey = await db.Surveys.FindAsync([id], ct);
            if (survey is null) return Results.NotFound();
            if (survey.Closed || survey.ClosesOn < DateOnly.FromDateTime(DateTime.UtcNow)) return Results.Conflict("This survey is closed.");
            if (r.Score < survey.MinScore || r.Score > survey.MaxScore) return Results.BadRequest($"The score must be between {survey.MinScore} and {survey.MaxScore}.");
            if (r.Comment?.Length > 1000) return Results.BadRequest("Comment: 1000 characters max.");
            if (await db.Participations.AnyAsync(p => p.SurveyId == id && p.EmployeeId == me, ct)) return Results.Conflict("You already answered. Thank you!");

            // Two rows, one transaction, nothing linking them.
            db.Participations.Add(new SurveyParticipation { SurveyId = id, EmployeeId = me });
            db.Responses.Add(new SurveyResponse { Id = Guid.NewGuid(), SurveyId = id, Score = r.Score, Comment = string.IsNullOrWhiteSpace(r.Comment) ? null : r.Comment.Trim() });
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateException) { return Results.Conflict("You already answered. Thank you!"); } // two clicks at the same time: the primary key wins
            return Results.NoContent();
        });

        api.MapGet("/surveys/{id:guid}/results", async (Guid id, EngagementContext db, CancellationToken ct) =>
        {
            var survey = await db.Surveys.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);
            if (survey is null) return Results.NotFound();
            var responses = await db.Responses.AsNoTracking().Where(r => r.SurveyId == id).ToListAsync(ct);
            // How many answers are needed before results are shown is a company setting (data), not a constant.
            var threshold = (int)await db.NumberSettingAsync("AnonymityThreshold", ct);
            if (responses.Count < threshold)
                return Results.Ok(new { survey.Question, survey.Kind, Responses = responses.Count, Hidden = true, Threshold = threshold });

            var distribution = Enumerable.Range(survey.MinScore, survey.MaxScore - survey.MinScore + 1)
                .Select(score => new { Score = score, Count = responses.Count(r => r.Score == score) });
            int? enps = survey.Kind == SurveyKind.ENps ? EnpsCalculator.Calculate(responses.Select(r => r.Score).ToList()) : null;
            return Results.Ok(new
            {
                survey.Question, survey.Kind, Responses = responses.Count, Hidden = false,
                Average = Math.Round(responses.Average(r => r.Score), 1), Enps = enps, Distribution = distribution,
                Comments = responses.Where(r => r.Comment != null).Select(r => r.Comment).OrderBy(_ => Random.Shared.Next()).ToList() // shuffled: order says nothing
            });
        }).RequireAuthorization(Policies.AdminOnly);
    }
}

// eNPS = % promoters (9-10) - % detractors (0-6). From -100 to +100. 7-8 = passives, they don't count.
public static class EnpsCalculator
{
    public static int Calculate(IReadOnlyCollection<int> scores) =>
        scores.Count == 0 ? 0 : (int)Math.Round((scores.Count(s => s >= 9) - scores.Count(s => s <= 6)) * 100.0 / scores.Count);
}
