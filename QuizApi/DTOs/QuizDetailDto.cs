// Response DTO for full quiz details (when starting a quiz)
using QuizApi.DTOs;

public class QuizDetailDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int CategoryId { get; set; }
    public int TimeLimitInMinutes { get; set; }
    public List<QuestionDto> Questions { get; set; } = new();
}