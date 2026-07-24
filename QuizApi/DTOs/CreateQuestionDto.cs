namespace QuizApi.DTOs
{
    public class CreateQuestionDto
    {
        public string Text { get; set; } = string.Empty;
        public List<CreateOptionDto> Options { get; set; } = new();
    }
}