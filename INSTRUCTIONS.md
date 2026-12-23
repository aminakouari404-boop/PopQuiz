# PopQuiz User Guide and Quiz Pack Format

## Using PopQuiz

PopQuiz runs in the background from the Windows notification area. Its icon
near the clock opens a menu where you can show a question immediately, pause
or resume the timer, load a pack, reload the active pack, and change the
question interval or screen position. Double-clicking the icon also shows a
question.

By default, a question appears every 10 minutes. PopQuiz chooses a question at
random and avoids immediately repeating the previous one when the pack has
multiple questions. Answering reveals the correct answer; the overlay then
closes automatically. “+5 min / Skip” closes the question and delays the next
one by five minutes. “×” only closes the current question.

Preferences are stored in `%LocalAppData%\PopQuiz\settings.json`. This file is
separate from a question pack: it contains application preferences, not quiz
content.

### Choosing or loading a pack

On first launch, PopQuiz looks for `default.pquiz` next to the executable. If
the file does not exist, the app creates a sample pack. If the executable's
folder is not writable, the pack is created in `%LocalAppData%\PopQuiz`.

To load another pack, choose the import option from the notification-area
icon's menu, then browse for a file or drop it into the import window. The
pack is validated before loading; its name, version, and question count are
shown. Importing does not modify the selected file. You can also pass a
`.pquiz` or `.json` file path as a startup argument to open that pack directly.

The option to open the active pack in its associated editor opens the file on
disk. After editing it, choose “Reload pack” to apply the changes.

## `.pquiz`, `.json`, and `settings.json`

A `.pquiz` file is a UTF-8 JSON text file. The `.pquiz` extension simply marks
it as a PopQuiz pack; it is not a binary or compressed format. You can open
and edit it with a text editor.

A standard `.json` file can contain exactly the same pack format and can be
imported in the same way. The extension does not change the data structure:
`.pquiz` is the intended extension for packs, while `.json` is a generic
extension also accepted when importing or opening a pack at startup.

Do not confuse these pack files with `%LocalAppData%\PopQuiz\settings.json`.
PopQuiz creates and manages that file to remember preferences; it is not a
quiz pack.

## Pack structure

The document must be a JSON object with these properties:

| Property | Type | Requirement |
| --- | --- | --- |
| `packName` | string | Required and non-empty; the name shown during import. |
| `version` | string | Required and non-empty; the pack's declared version. |
| `questions` | array | Required and must contain at least one question. |

Each item in `questions` must contain:

| Property | Type | Requirement |
| --- | --- | --- |
| `id` | string | Required and unique within this pack. |
| `category` | string | Required and non-empty. |
| `question` | string | Required and non-empty; the question text. |
| `choices` | array of strings | 2 to 4 answers; none may be empty. |
| `correctIndex` | integer | Zero-based index of the correct answer in `choices`. |

Complete example:

```json
{
  "packName": "Networking",
  "version": "1.0",
  "questions": [
    {
      "id": "net-001",
      "category": "Networking",
      "question": "Which port is used by HTTPS by default?",
      "choices": ["21", "53", "80", "443"],
      "correctIndex": 3
    }
  ]
}
```

In this example, `correctIndex` is `3`: indexes start at zero, so the fourth
answer (`443`) is correct. If you add, remove, or reorder answers, make sure
this index still points to the correct one.

Property names use camelCase as shown. The JSON must be valid: do not add
comments, omit commas between properties, or use anything other than double
quotes around property names and strings. Save the file as UTF-8 to preserve
accented and other non-ASCII characters.

## Validation and errors

Before loading, PopQuiz checks that the JSON can be read; that the metadata
and question array are present; that each question has its required fields;
that IDs are unique; that each answer list contains 2 to 4 non-empty strings;
and that `correctIndex` refers to an existing answer.

An empty file, malformed JSON, or invalid pack is rejected with a message
describing the problem. Fix the file, then select it again or choose “Reload
pack”.
