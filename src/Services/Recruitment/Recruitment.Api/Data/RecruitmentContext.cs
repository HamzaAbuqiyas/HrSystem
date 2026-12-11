using MassTransit;
using BuildingBlocks.ReferenceData;
using Microsoft.EntityFrameworkCore;
using Recruitment.Api.Models;

namespace Recruitment.Api.Data;

public class RecruitmentContext(DbContextOptions<RecruitmentContext> options) : DbContext(options)
{
    public DbSet<JobOpening> Jobs => Set<JobOpening>();
    public DbSet<Candidate> Candidates => Set<Candidate>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<JobOpening>(e =>
        {
            e.Property(j => j.Title).HasMaxLength(100);
            e.Property(j => j.DepartmentName).HasMaxLength(100);
            e.Property(j => j.Location).HasMaxLength(100);
            e.Property(j => j.Description).HasMaxLength(4000);
            e.Property(j => j.CreatedBy).HasMaxLength(256);
            e.Property(j => j.SalaryMin).HasPrecision(18, 2);
            e.Property(j => j.SalaryMax).HasPrecision(18, 2);
            e.Property(j => j.EmploymentType).HasMaxLength(50);
            e.Property(j => j.Status).HasConversion<string>().HasMaxLength(20);
            e.HasMany(j => j.Candidates).WithOne(c => c.JobOpening).HasForeignKey(c => c.JobOpeningId);
        });
        b.Entity<Candidate>(e =>
        {
            e.HasIndex(c => new { c.JobOpeningId, c.Email }).IsUnique(); // one application per person per job
            e.Property(c => c.FullName).HasMaxLength(150);
            e.Property(c => c.Email).HasMaxLength(256);
            e.Property(c => c.Phone).HasMaxLength(30);
            e.Property(c => c.CoverLetter).HasMaxLength(4000);
            e.Property(c => c.Notes).HasMaxLength(2000);
            e.Property(c => c.Stage).HasConversion<string>().HasMaxLength(20);
        });
        b.AddReferenceData(); // Lookups + Settings tables (admin-managed reference data)
        b.AddOutboxMessageEntity();
        b.AddOutboxStateEntity();
    }
}
