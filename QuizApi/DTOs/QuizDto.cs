using System.ComponentModel.DataAnnotations;

namespace QuizApi.DTOs;

public class QuizDto
{
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    [Required]
    public int CategoryId { get; set; }

    public int TimeLimitInMinutes { get; set; } = 10;

    public List<QuestionDto> Questions { get; set; } = new();
    public string? CategoryName { get; internal set; }

    public double PassingPercentage { get; set; }

    public int QuestionsCount { get; set; }
}

public class QuestionDto
{
    public int Id { get; set; }

    [Required]
    public string Text { get; set; } = string.Empty;

    public List<OptionDto> Options { get; set; } = new();
}

public class OptionDto
{
    public int Id { get; set; }

    [Required]
    public string Text { get; set; } = string.Empty;

    // Set to true only when creating/editing; hidden when non-creators play the quiz
    public bool IsCorrect { get; set; }
}