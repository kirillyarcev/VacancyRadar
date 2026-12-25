using Microsoft.EntityFrameworkCore;
using VacancyRadar.Domain.Entities;

namespace VacancyRadar.Infrastructure;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Vacancy> Vacancies => Set<Vacancy>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<VacancySkill> VacancySkills => Set<VacancySkill>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Vacancy: unique identity per source (used by the parser's no-duplicate save)
        modelBuilder.Entity<Vacancy>(entity =>
        {
            entity.HasIndex(v => new { v.Source, v.ExternalId }).IsUnique();

            entity.Property(v => v.Source).HasMaxLength(100).IsRequired();
            entity.Property(v => v.ExternalId).HasMaxLength(200).IsRequired();
            entity.Property(v => v.Title).HasMaxLength(500).IsRequired();
            entity.Property(v => v.Url).HasMaxLength(2048).IsRequired();
            entity.Property(v => v.Location).HasMaxLength(300);
            entity.Property(v => v.Currency).HasMaxLength(10);
            entity.Property(v => v.SalaryMin).HasPrecision(18, 2);
            entity.Property(v => v.SalaryMax).HasPrecision(18, 2);

            entity.HasOne(v => v.Company)
                  .WithMany(c => c.Vacancies)
                  .HasForeignKey(v => v.CompanyId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // Company: deduplicated by name
        modelBuilder.Entity<Company>(entity =>
        {
            entity.HasIndex(c => c.Name).IsUnique();
            entity.Property(c => c.Name).HasMaxLength(300).IsRequired();
            entity.Property(c => c.Url).HasMaxLength(2048);
        });

        // Skill: deduplicated by name, many-to-many with Vacancy
        modelBuilder.Entity<Skill>(entity =>
        {
            entity.HasIndex(s => s.Name).IsUnique();
            entity.Property(s => s.Name).HasMaxLength(100).IsRequired();
        });

        // Vacancy - Skill: intermediate many-to-many entity
        modelBuilder.Entity<VacancySkill>(entity =>
        {
            entity.ToTable("VacancySkill");
            entity.HasKey(vs => new { vs.VacancyId, vs.SkillId });

            entity.HasOne(vs => vs.Vacancy)
                .WithMany()
                .HasForeignKey(vs => vs.VacancyId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(vs => vs.Skill)
                .WithMany()
                .HasForeignKey(vs => vs.SkillId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Many-to-many relationship: established through VacancySkill
        modelBuilder.Entity<Vacancy>()
            .HasMany(v => v.Skills)
            .WithMany(s => s.Vacancies)
            .UsingEntity<VacancySkill>(
                j => j.HasOne(vs => vs.Skill)
                    .WithMany()
                    .HasForeignKey(vs => vs.SkillId),
                j => j.HasOne(vs => vs.Vacancy)
                    .WithMany()
                    .HasForeignKey(vs => vs.VacancyId),
                j => j.ToTable("VacancySkill"));
    }
}
