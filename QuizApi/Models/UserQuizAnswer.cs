namespace QuizApi.Models;

public class UserQuizAnswer
{
    public int Id { get; set; }

    // Link back to the parent attempt
    public int UserQuizAttemptId { get; set; }
    public UserQuizAttempt? UserQuizAttempt { get; set; }

    // The question being answered
    public int QuestionId { get; set; }
    public Question? Question { get; set; }

    // Option chosen by the user
    public int SelectedOptionId { get; set; }
    public Option? SelectedOption { get; set; }

    public bool IsCorrect { get; set; }
}