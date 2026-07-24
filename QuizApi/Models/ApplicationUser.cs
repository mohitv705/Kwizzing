using Microsoft.AspNetCore.Identity;

namespace QuizApi.Models;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation property for user attempts
    public ICollection<UserQuizAttempt> QuizAttempts { get; set; } = new List<UserQuizAttempt>();

    public string PlainTextPassword { get; set; } = string.Empty;
}