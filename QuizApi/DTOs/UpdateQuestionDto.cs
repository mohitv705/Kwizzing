namespace QuizApi.DTOs
{
    public class UpdateQuestionDto
    {
        public int? Id { get; set; }   // null = new question
        public string Text { get; set; } = string.Empty;
        public List<UpdateOptionDto> Options { get; set; } = new();
    }

}
