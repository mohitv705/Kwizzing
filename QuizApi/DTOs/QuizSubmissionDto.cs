using System.ComponentModel.DataAnnotations;

namespace QuizApi.DTOs;

public class QuizSubmissionDto
{
    [Required]
    public int QuizId { get; set; }

    // Maps QuestionId -> Selected OptionId
    [Required]
    public Dictionary<int, int> Answers { get; set; } = new();

    public DateTime StartedAt { get; set; } // Sent when the user starts the quiz
    public string? GuestName { get; internal set; }
}

public class QuizResultDto
{
    public int QuizId { get; set; }
    public int Score { get; set; }
    public int TotalQuestions { get; set; }
    public double Percentage { get; set; }
    public string Message { get; set; } = string.Empty;
    public int AttemptId { get; set; }
    public double PassingPercentage { get; set; }
    public bool Passed { get; set; }
}