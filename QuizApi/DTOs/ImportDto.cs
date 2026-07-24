namespace QuizApi.DTOs
{
    // --- DTOs required for JSON import ---
    public class ImportQuizQuestionsDto
    {
        public List<ImportQuestionDto> Questions { get; set; } = new();
    }

    public class ImportQuestionDto
    {
        public string Text { get; set; } = string.Empty;
        public List<ImportOptionDto> Options { get; set; } = new();
    }

    public class ImportOptionDto
    {
        public string Text { get; set; } = string.Empty;
        public bool IsCorrect { get; set; }
    }
}
