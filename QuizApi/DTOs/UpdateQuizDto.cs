namespace QuizApi.DTOs;

public class UpdateQuizDto
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public List<UpdateQuestionDto> Questions { get; set; } = new();
    public int? TimeLimitInMinutes { get; set; }
    public int PassingPercentage { get; set; }
}
