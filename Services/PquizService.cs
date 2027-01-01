using System.IO;
using System.Text.Json;
using PopQuiz.Models;

namespace PopQuiz.Services;

public sealed class PquizService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public PquizPack Load(string path)
    {
        var json = File.ReadAllText(path);
        var pack = JsonSerializer.Deserialize<PquizPack>(json, JsonOptions)
            ?? throw new InvalidDataException("Le document JSON est vide ou ne contient pas d'objet pack.");
        Validate(pack);
        return pack;
    }

    public void WriteDefaultPack(string path)
    {
        var pack = new PquizPack
        {
            PackName = "Pack de démonstration",
            Version = "1.0",
            Questions =
            [
                new QuizQuestion
                {
                    Id = "math-001",
                    Category = "Maths",
                    Question = "Combien vaut 7 × 8 ?",
                    Choices = ["54", "56", "64", "48"],
                    CorrectIndex = 1
                },
                new QuizQuestion
                {
                    Id = "nsi-001",
                    Category = "NSI",
                    Question = "Quelle structure suit le principe LIFO ?",
                    Choices = ["Une file", "Une pile", "Un graphe", "Une table de hachage"],
                    CorrectIndex = 1
                },
                new QuizQuestion
                {
                    Id = "japonais-001",
                    Category = "Japonais",
                    Question = "Que signifie « 水 » (mizu) ?",
                    Choices = ["Feu", "Vent", "Eau", "Montagne"],
                    CorrectIndex = 2
                }
            ]
        };

        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(path, JsonSerializer.Serialize(pack, JsonOptions));
    }

    private static void Validate(PquizPack pack)
    {
        if (string.IsNullOrWhiteSpace(pack.PackName) || string.IsNullOrWhiteSpace(pack.Version))
        {
            throw new InvalidDataException("Les métadonnées 'packName' et 'version' sont obligatoires.");
        }

        if (pack.Questions is null || pack.Questions.Count == 0)
        {
            throw new InvalidDataException("Le pack ne contient aucune question.");
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < pack.Questions.Count; index++)
        {
            var question = pack.Questions[index];
            if (question is null
                || string.IsNullOrWhiteSpace(question.Id)
                || string.IsNullOrWhiteSpace(question.Category)
                || string.IsNullOrWhiteSpace(question.Question))
            {
                throw new InvalidDataException($"La question {index + 1} doit avoir un id, une catégorie et un énoncé.");
            }

            if (!ids.Add(question.Id))
            {
                throw new InvalidDataException($"L'identifiant de question '{question.Id}' est utilisé plusieurs fois.");
            }

            if (question.Choices is null || question.Choices.Count is < 2 or > 4 || question.Choices.Any(string.IsNullOrWhiteSpace))
            {
                throw new InvalidDataException($"La question '{question.Id}' doit avoir entre 2 et 4 réponses non vides.");
            }

            if (question.CorrectIndex < 0 || question.CorrectIndex >= question.Choices.Count)
            {
                throw new InvalidDataException($"L'index de réponse correcte de '{question.Id}' est hors limites.");
            }

            if (question.Reverse is not null)
            {
                var reverse = question.Reverse;
                if (string.IsNullOrWhiteSpace(reverse.Question)
                    || reverse.Choices is null
                    || reverse.Choices.Count is < 2 or > 4
                    || reverse.Choices.Any(string.IsNullOrWhiteSpace))
                {
                    throw new InvalidDataException($"La propriété 'questions[{index}].reverse' de '{question.Id}' doit contenir un énoncé et entre 2 et 4 réponses non vides.");
                }
                if (reverse.CorrectIndex < 0 || reverse.CorrectIndex >= reverse.Choices.Count)
                {
                    throw new InvalidDataException($"La propriété 'questions[{index}].reverse.correctIndex' de '{question.Id}' est hors limites.");
                }
            }
        }
    }
}