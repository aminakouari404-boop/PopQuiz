namespace PopQuiz.Models;

public sealed class QuizQuestion
{
    public string Id { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Question { get; set; } = string.Empty;
    public List<string> Choices { get; set; } = [];
    public int CorrectIndex { get; set; }
    public ReverseQuestion? Reverse { get; set; }
}

public sealed class ReverseQuestion
{
    public string Question { get; set; } = string.Empty;
    public List<string> Choices { get; set; } = [];
    public int CorrectIndex { get; set; }
}