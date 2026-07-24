namespace QuizApi.Models
{
    public class Question
    {
        public int Id { get; set; }
        public int QuizId { get; set; }
        public Quiz? Quiz { get; set; }

        public string Text { get; set; } = string.Empty;
        public string? ImageUrl { get; set; } // Supporting optional images/media
        public int Points { get; set; } = 10;
        public int PenaltyPoints { get; set; } = 5; // Keeps your original -5 rule!

        public ICollection<Option> Options { get; set; } = new List<Option>();
    }
}
