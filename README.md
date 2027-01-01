# PopQuiz

PopQuiz is a .NET 8 WPF application that runs in the Windows notification area and periodically displays questions. It supports standard `.pquiz` / `.json` packs and optional `.pcfg` behavior profiles.

For the full user guide, `.pquiz` / `.pcfg` formats, UI features, and examples, see [DOCUMENTATION.md](DOCUMENTATION.md).

## How it works

- No main window opens at startup. A small welcome window lets you know PopQuiz is running near the clock; clicking “Got it” closes the welcome window without quitting the app. The custom PopQuiz icon remains in the notification area.
- The timer uses `DispatcherTimer` and fires every 10 minutes by default.
- A question is chosen at random without immediately repeating the previous question, unless the pack contains only one question.
- The borderless, dark-themed window stays on top. It appears in the bottom-right corner by default; the menu lets you choose the top-right corner.
- The overlay uses `ShowActivated="False"`, `WS_EX_NOACTIVATE`, and the `MA_NOACTIVATE` return value for `WM_MOUSEACTIVATE`. It does not activate the window or take focus when it appears. Its buttons remain clickable if you choose to use them.
- After you answer, the correct answer appears in green and an incorrect answer in red; the window then closes after 1.5 seconds. “+5 min / Skip” closes the question and delays the next one by five minutes. “×” only closes the current question.
- You can change the interval and screen corner in the menu. These preferences are saved in `%LocalAppData%\PopQuiz\settings.json`.

Not stealing focus does not mean the overlay can appear in every graphics mode: exclusive full-screen may hide it. Games with anti-cheat software may block overlays or discourage their use; follow the rules for the game you are playing.

## `.pquiz` format

A `.pquiz` file is standard UTF-8 JSON with a custom file extension. The root object contains `packName`, `version`, and `questions`. Each question has a unique `id`, a `category`, a `question`, 2 to 4 strings in `choices`, and a `correctIndex` that identifies the correct answer using a zero-based index.

Example (the JSON below contains no comments; JSON does not support comments):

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

`correctIndex: 3` points to the fourth value in `choices`. Metadata, IDs, categories, question text, and answers must not be empty. Question IDs must be unique. An empty, malformed, or invalid file is rejected with an error message or notification; the app keeps running.

## Usage

Right-click the notification-area icon to show a question, pause or resume the timer, load a pack, open the active file in its associated editor, reload the pack, change the interval, or choose the screen corner. Double-clicking the icon also shows a question.

The import flow opens a custom PopQuiz window: browse folders in the built-in browser or drop a `.json`/`.pquiz` file in the drop area. The file is validated and its pack name and question count are shown before you confirm loading. Standard JSON files are accepted even when their extension is not `.pquiz`.

On first launch, PopQuiz uses `default.pquiz` next to the executable. If the file is missing, it creates one; if that folder is not writable, it creates the file in `%LocalAppData%\PopQuiz`. A `.pquiz` or `.json` path passed as a command-line argument takes priority, which also enables “Open with”.

## Build and publish

Requirements: .NET 8 SDK and Windows (WPF is not supported as a native app on other platforms).

From the folder containing `PopQuiz.csproj`:

```powershell
dotnet restore .\PopQuiz.csproj -r win-x64 --source https://api.nuget.org/v3/index.json
dotnet publish .\PopQuiz.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true --no-restore
```

The published executable is at `bin\Release\net8.0-windows\win-x64\publish\PopQuiz.exe`. `default.pquiz` is copied into the publish folder and can be edited or replaced with your own packs. To publish for another Windows architecture, change the runtime (for example, `win-arm64`) in the command and in the project's `RuntimeIdentifier`.

## Build the Windows installer

Install Inno Setup 6, then run this from the repository root in PowerShell:

```powershell
.\installer\Build-Installer.cmd
```

The script publishes the self-contained `win-x64` app and creates `installer\output\PopQuiz-Setup.exe`. The installer is per-user (no administrator prompt), adds PopQuiz to the Start menu and Windows' installed-apps list, and offers an optional desktop shortcut.

## Known limitations

- Overlays are not guaranteed to appear in exclusive full-screen; borderless windowed mode is recommended.
- A game running with higher privileges than PopQuiz may prevent the overlay from appearing or its controls from receiving clicks.
- Some anti-cheat systems prohibit overlays or may consider them suspicious. PopQuiz does not inject into games, but check the rules for the game and its anti-cheat.
- The single-file option is configured for `win-x64`; the `.pquiz` data file remains external so it can be edited.
