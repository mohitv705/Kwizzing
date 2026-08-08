namespace QuizApi.DTOs;

public class GenerateAiQuestionsDto
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.StringLength(200, MinimumLength = 2)]
    public string Topic { get; set; } = string.Empty;
    [System.ComponentModel.DataAnnotations.Range(1, 20)]
    public int QuestionCount { get; set; } = 5;
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.RegularExpression("^(Easy|Medium|Hard)$", ErrorMessage = "Difficulty must be Easy, Medium, or Hard.")]
    public string Difficulty { get; set; } = "Medium";
}

// Temporary class used to deserialize the AI's JSON output
public class AiGeneratedQuestion
{
    public string Text { get; set; } = string.Empty;
    public List<AiGeneratedOption> Options { get; set; } = new();
}

public class AiGeneratedOption
{
    public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
}
