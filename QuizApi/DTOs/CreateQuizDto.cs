namespace QuizApi.DTOs
{
    public class CreateQuizDto
    {
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int CategoryId { get; set; }
        public int TimeLimitInMinutes { get; set; } // Add this property
        public List<CreateQuestionDto> Questions { get; set; } = new();
        public int PassingPercentage { get;  set; }
    }
}
