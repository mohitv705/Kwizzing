using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using QuizApi.Models;

namespace QuizApi.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Quiz> Quizzes => Set<Quiz>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<Option> Options => Set<Option>();
    public DbSet<UserQuizAttempt> UserQuizAttempts => Set<UserQuizAttempt>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<UserQuizAnswer> UserQuizAnswers { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 1. Quiz -> Category Relationship
        modelBuilder.Entity<Quiz>()
            .HasOne(q => q.Category)
            .WithMany(c => c.Quizzes)
            .HasForeignKey(q => q.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // 2. Question -> Quiz Relationship
        modelBuilder.Entity<Question>()
            .HasOne(q => q.Quiz)
            .WithMany(qz => qz.Questions)
            .HasForeignKey(q => q.QuizId)
            .OnDelete(DeleteBehavior.Cascade);

        // 3. Option -> Question Relationship
        modelBuilder.Entity<Option>()
            .HasOne(o => o.Question)
            .WithMany(q => q.Options)
            .HasForeignKey(o => o.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);

        // 4. UserQuizAttempt -> User Relationship (Set null if user is deleted)
        modelBuilder.Entity<UserQuizAttempt>()
            .HasOne(a => a.User)
            .WithMany(u => u.QuizAttempts)
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        // 5. UserQuizAttempt -> Quiz Relationship
        modelBuilder.Entity<UserQuizAttempt>()
            .HasOne(a => a.Quiz)
            .WithMany()
            .HasForeignKey(a => a.QuizId)
            .OnDelete(DeleteBehavior.Restrict);

        // -------------------------------------------------------------------
        // 6. UserQuizAnswer Relationships (PREVENTS CASCADE PATH CONFLICTS)
        // -------------------------------------------------------------------

        // Attempt -> Answers (Cascade delete answers when an attempt is deleted)
        modelBuilder.Entity<UserQuizAnswer>()
            .HasOne(a => a.UserQuizAttempt)
            .WithMany(m => m.UserQuizAnswers)
            .HasForeignKey(a => a.UserQuizAttemptId)
            .OnDelete(DeleteBehavior.Cascade);

        // Answer -> Question (Restrict to break SQL Server multi-cascade path)
        modelBuilder.Entity<UserQuizAnswer>()
            .HasOne(a => a.Question)
            .WithMany()
            .HasForeignKey(a => a.QuestionId)
            .OnDelete(DeleteBehavior.Restrict);

        // Answer -> SelectedOption (Restrict to break SQL Server multi-cascade path)
        modelBuilder.Entity<UserQuizAnswer>()
            .HasOne(a => a.SelectedOption)
            .WithMany()
            .HasForeignKey(a => a.SelectedOptionId)
            .OnDelete(DeleteBehavior.Restrict);

        // --- Seed Data ---
        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "G.K Quiz", Description = "General Knowledge and World Trivia" },
            new Category { Id = 2, Name = "TV & Entertainment", Description = "Movies, Television Shows, and Pop Culture" }
        );

        modelBuilder.Entity<SystemSetting>().HasData(
            new SystemSetting
            {
                Id = 1,
                Key = "SaveGuestAttempts",
                Value = "true",
                Description = "Toggles whether unregistered guest attempts are persisted in the database.",
                LastUpdated = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new SystemSetting
            {
                Id = 2,
                Key = "MaintenanceMode",
                Value = "false",
                Description = "Toggles maintenance mode to block non-admin quiz submissions.",
                LastUpdated = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );
    }
}