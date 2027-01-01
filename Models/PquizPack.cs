namespace PopQuiz.Models;

public sealed class PquizPack
{
    public string PackName { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string? Type { get; set; }
    public List<QuizQuestion> Questions { get; set; } = [];
}