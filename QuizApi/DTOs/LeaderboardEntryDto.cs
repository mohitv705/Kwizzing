namespace QuizApi.DTOs;

public class LeaderboardEntryDto
{
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public int HighestScore { get; set; }
    public int TotalQuestions { get; set; }
    public double HighestPercentage { get; set; }
    public DateTime AchievedAt { get; set; }
}