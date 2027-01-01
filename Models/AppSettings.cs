namespace PopQuiz.Models;

public sealed class AppSettings
{
    public int IntervalMinutes { get; set; } = 10;
    public bool PopupAtTop { get; set; }
    public string? ActivePackPath { get; set; }
}