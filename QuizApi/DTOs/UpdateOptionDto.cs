namespace QuizApi.DTOs
{
    public class UpdateOptionDto
    {
        public int? Id { get; set; }   // null = new option
        public string Text { get; set; } = string.Empty;
        public bool IsCorrect { get; set; }
    }
}
