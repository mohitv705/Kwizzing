namespace QuizApi.Models;

public class UserQuizAttempt
{
    public int Id { get; set; }

    // Registered user link
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    // Guest details
    public string? GuestName { get; set; }
    public string? GuestToken { get; set; }

    public int QuizId { get; set; }
    public Quiz? Quiz { get; set; }

    public int Score { get; set; }
    public int TotalQuestions { get; set; }
    public double Percentage { get; set; }

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime CompletedAt { get; set; } = DateTime.UtcNow;

    // ADD THIS: Navigation collection for detailed answers
    public ICollection<UserQuizAnswer> UserQuizAnswers { get; set; } = new List<UserQuizAnswer>();
}