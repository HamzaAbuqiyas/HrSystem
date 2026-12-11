using Engagement.Api.Models;
using MassTransit;
using BuildingBlocks.ReferenceData;
using Microsoft.EntityFrameworkCore;

namespace Engagement.Api.Data;

public class EngagementContext(DbContextOptions<EngagementContext> options) : DbContext(options)
{
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<Survey> Surveys => Set<Survey>();
    public DbSet<SurveyResponse> Responses => Set<SurveyResponse>();
    public DbSet<SurveyParticipation> Participations => Set<SurveyParticipation>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Announcement>(e =>
        {
            e.HasIndex(a => a.PublishedAtUtc);
            e.Property(a => a.Title).HasMaxLength(200);
            e.Property(a => a.Body).HasMaxLength(4000);
            e.Property(a => a.Author).HasMaxLength(256);
            e.Property(a => a.Category).HasMaxLength(50);
        });
        b.Entity<Survey>(e =>
        {
            e.Property(s => s.Question).HasMaxLength(300);
            e.Property(s => s.Kind).HasConversion<string>().HasMaxLength(20);
            e.Ignore(s => s.MinScore);
            e.Ignore(s => s.MaxScore);
        });
        b.Entity<SurveyResponse>(e =>
        {
            e.HasIndex(r => r.SurveyId);
            e.Property(r => r.Comment).HasMaxLength(1000);
        });
        b.Entity<SurveyParticipation>().HasKey(p => new { p.SurveyId, p.EmployeeId }); // composite key = one answer per person
        b.AddReferenceData(); // Lookups + Settings tables (admin-managed reference data)
        b.AddOutboxMessageEntity();
        b.AddOutboxStateEntity();
    }
}
