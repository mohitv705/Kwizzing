namespace QuizApi.Models;

public class Quiz
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public string CreatorId { get; set; } = string.Empty;
    public ApplicationUser? Creator { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<Question> Questions { get; set; } = new List<Question>();

    // In Models/Quiz.cs
    public int? TimeLimitInMinutes { get; set; } // Null or 0 = No time limit
    public double PassingPercentage { get; set; } = 50;
}



