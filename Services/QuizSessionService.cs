using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PopQuiz.Models;

namespace PopQuiz.Services;

public sealed class QuizSessionState
{
    public int Streak { get; set; }
    public Dictionary<string, int> PassageCounts { get; set; } = new(StringComparer.Ordinal);
    public Dictionary<string, Dictionary<string, int>> Transitions { get; set; } = new(StringComparer.Ordinal);
    public string? LastQuestionId { get; set; }
}

public sealed class PresentedQuestion
{
    public required QuizQuestion Question { get; init; }
    public bool Reverse { get; init; }
    public string DisplayQuestion { get; init; } = string.Empty;
    public List<string> Choices { get; init; } = [];
    public int CorrectIndex { get; init; }
    public List<string> AcceptedAnswers { get; init; } = [];
}

public sealed record WritingResult(bool Correct, bool WasTypo, string Correction);

public sealed class QuizSessionService
{
    private readonly PquizPack _pack;
    private readonly PcfgProfile _profile;
    private readonly QuizSessionState _state;
    private readonly string _statePath;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public QuizSessionService(PquizPack pack, PcfgProfile profile)
    {
        _pack = pack;
        _profile = profile;
        var source = $"{pack.PackName}|{pack.Version}|{string.Join("|", pack.Questions.Select(q => q.Id))}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(source));
        var key = Convert.ToHexString(hash)[..16].ToLowerInvariant();
        _statePath = Path.Combine(AppSettingsStore.SettingsDirectory, $"session-{key}.json");
        _state = LoadState();
    }

    public int Streak => _state.Streak;
    public PcfgProfile Profile => _profile;

    public PresentedQuestion SelectNext()
    {
        if (_profile.Scheduler.ResetOnComplete
            && _pack.Questions.Count > 0
            && _pack.Questions.All(q => _state.PassageCounts.TryGetValue(q.Id, out var seen) && seen > 0))
        {
            _state.PassageCounts.Clear();
        }
        var candidates = _pack.Questions.Where(q => q.Id != _state.LastQuestionId).ToArray();
        if (candidates.Length == 0) candidates = _pack.Questions.ToArray();

        if (_profile.Scheduler.Mode.Contains("weighted", StringComparison.Ordinal))
        {
            candidates = WeightedCandidates(candidates);
        }
        var question = candidates[Random.Shared.Next(candidates.Length)];
        var reverse = false;
        var displayQuestion = question.Question;
        var choices = question.Choices.ToList();
        var correctIndex = question.CorrectIndex;
        var acceptedAnswers = new List<string> { choices[correctIndex] };

        if (_profile.DirectionMode == "bidirectional")
        {
            if (question.Reverse is not null)
            {
                if (Random.Shared.Next(2) == 0)
                {
                    reverse = true;
                    displayQuestion = question.Reverse.Question;
                    choices = question.Reverse.Choices.ToList();
                    correctIndex = question.Reverse.CorrectIndex;
                    acceptedAnswers = [choices[correctIndex]];
                }
            }
            else if (_profile.GenerateReverse)
            {
                var distinctAnswers = _pack.Questions
                    .Where(q => q.Category == question.Category && q.Id != question.Id)
                    .Select(q => q.Question)
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Take(3)
                    .ToList();
                if (distinctAnswers.Count >= 3)
                {
                    var answer = question.Question;
                    var reverseChoices = distinctAnswers.Append(answer).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                    reverseChoices = reverseChoices.Take(4).OrderBy(_ => Random.Shared.Next()).ToList();
                    correctIndex = reverseChoices.FindIndex(s => s.Equals(answer, StringComparison.OrdinalIgnoreCase));
                    choices = reverseChoices;
                    displayQuestion = $"Que signifie « {question.Choices[question.CorrectIndex]} » ?";
                    acceptedAnswers = [answer];
                    reverse = true;
                }
            }
        }

        _state.PassageCounts.TryGetValue(question.Id, out var count);
        _state.PassageCounts[question.Id] = count + 1;
        if (!string.IsNullOrWhiteSpace(_state.LastQuestionId))
        {
            if (!_state.Transitions.TryGetValue(_state.LastQuestionId, out var nextCounts))
            {
                nextCounts = new Dictionary<string, int>(StringComparer.Ordinal);
                _state.Transitions[_state.LastQuestionId] = nextCounts;
            }
            nextCounts.TryGetValue(question.Id, out count);
            nextCounts[question.Id] = count + 1;
        }
        _state.LastQuestionId = question.Id;
        SaveState();

        return new PresentedQuestion
        {
            Question = question,
            Reverse = reverse,
            DisplayQuestion = displayQuestion,
            Choices = choices,
            CorrectIndex = correctIndex,
            AcceptedAnswers = acceptedAnswers
        };
    }

    public bool IsWritingMode() =>
        _profile.AnswerMode == "writing_only"
        || (_profile.AnswerMode == "adaptive_writing" && _state.Streak >= _profile.WritingStreakThreshold);

    public WritingResult CheckWrittenAnswer(PresentedQuestion presented, string input)
    {
        var tolerance = _profile.TypoTolerance;
        var normalizedInput = Normalize(input, tolerance);
        foreach (var answer in presented.AcceptedAnswers)
        {
            foreach (var variant in answer.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var normalizedAnswer = Normalize(variant, tolerance);
                var distance = DamerauLevenshtein(normalizedInput, normalizedAnswer);
                if (distance == 0)
                {
                    RecordCorrect();
                    return new WritingResult(true, false, variant);
                }
                if (tolerance.Enabled && distance <= GetMaxEdits(normalizedAnswer.Length, tolerance))
                {
                    RecordCorrect();
                    return new WritingResult(true, true, variant);
                }
            }
        }
        RecordWrong();
        return new WritingResult(false, false, presented.AcceptedAnswers.FirstOrDefault() ?? string.Empty);
    }

    public void RecordCorrect()
    {
        _state.Streak++;
        SaveState();
    }

    public void RecordWrong()
    {
        if (_profile.ResetStreakOnWrong) _state.Streak = 0;
        SaveState();
    }

    public void RecordMcqAnswer(bool correct)
    {
        if (correct) RecordCorrect(); else RecordWrong();
    }

    private QuizQuestion[] WeightedCandidates(QuizQuestion[] candidates)
    {
        var weights = candidates.Select(candidate =>
        {
            _state.PassageCounts.TryGetValue(candidate.Id, out var count);
            var weight = Math.Pow(Math.Max(0.05, _profile.Scheduler.CoveragePenalty), count);
            if (!string.IsNullOrWhiteSpace(_state.LastQuestionId)
                && _state.Transitions.TryGetValue(_state.LastQuestionId, out var nextCounts)
                && nextCounts.TryGetValue(candidate.Id, out var transitionCount))
            {
                weight += Math.Min(_profile.Scheduler.TransitionCap,
                    _profile.Scheduler.TransitionBoost * transitionCount);
            }
            return (candidate, weight);
        }).ToList();
        var total = weights.Sum(pair => pair.weight);
        var sample = Random.Shared.NextDouble() * total;
        var accumulated = 0d;
        foreach (var pair in weights)
        {
            accumulated += pair.weight;
            if (sample <= accumulated)
            {
                return [pair.candidate, .. candidates.Where(q => q.Id != pair.candidate.Id)];
            }
        }
        return candidates;
    }

    public static string Normalize(string value, TypoToleranceConfig tolerance)
    {
        var text = tolerance.CaseInsensitive ? value.Trim().ToLowerInvariant() : value.Trim();
        text = new string(text.Where(char.IsLetterOrDigit).ToArray());
        if (tolerance.IgnoreAccents)
        {
            var normalized = text.Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(normalized.Length);
            foreach (var character in normalized)
            {
                var category = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(character);
                if (category != System.Globalization.UnicodeCategory.NonSpacingMark) builder.Append(character);
            }
            text = builder.ToString().Normalize(NormalizationForm.FormC);
        }
        if (tolerance.GermanFoldings)
        {
            text = text.Replace("ß", "ss").Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue");
        }
        return text;
    }

    public static int DamerauLevenshtein(string source, string target)
    {
        var distance = new int[source.Length + 1, target.Length + 1];
        for (var i = 0; i <= source.Length; i++) distance[i, 0] = i;
        for (var j = 0; j <= target.Length; j++) distance[0, j] = j;
        for (var i = 1; i <= source.Length; i++)
        {
            for (var j = 1; j <= target.Length; j++)
            {
                var cost = source[i - 1] == target[j - 1] ? 0 : 1;
                distance[i, j] = Math.Min(
                    Math.Min(distance[i - 1, j] + 1, distance[i, j - 1] + 1),
                    distance[i - 1, j - 1] + cost);
                if (i > 1 && j > 1
                    && source[i - 1] == target[j - 2]
                    && source[i - 2] == target[j - 1])
                {
                    distance[i, j] = Math.Min(distance[i, j], distance[i - 2, j - 2] + cost);
                }
            }
        }
        return distance[source.Length, target.Length];
    }

    private static int GetMaxEdits(int length, TypoToleranceConfig tolerance)
    {
        foreach (var bracket in tolerance.Brackets.OrderBy(bracket => bracket.MaxLength ?? int.MaxValue))
        {
            if (!bracket.MaxLength.HasValue || length <= bracket.MaxLength.Value)
                return bracket.MaxEdits;
        }
        return 0;
    }

    private QuizSessionState LoadState()
    {
        try
        {
            if (File.Exists(_statePath))
                return JsonSerializer.Deserialize<QuizSessionState>(File.ReadAllText(_statePath), JsonOptions) ?? new QuizSessionState();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException) { }
        return new QuizSessionState();
    }

    private void SaveState()
    {
        try
        {
            Directory.CreateDirectory(AppSettingsStore.SettingsDirectory);
            File.WriteAllText(_statePath, JsonSerializer.Serialize(_state, JsonOptions));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
    }
}
