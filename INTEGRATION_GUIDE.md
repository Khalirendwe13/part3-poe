# CyberGuardBot — New Features Integration Guide

## Files Added

| File | Purpose |
|---|---|
| `QuizManager.cs` | Replaces original — adds 26 questions across 6 categories, difficulty levels |
| `LeaderboardManager.cs` | Static class — records & displays top scores and per-player history |
| `ReminderService.cs` | Background timer — fires Windows balloon notifications for due tasks |
| `UserProfileManager.cs` | JSON-backed user profiles in `%AppData%\CyberGuardBot\profiles\` |
| `ChatExportService.cs` | Export chat as TXT / CSV / JSON / HTML report |
| `TaskManager.Extensions.cs` | Partial class — adds CRUD, `GetDueReminders()`, `FormatTaskList()` |

---

## 1. QuizManager — Categories & More Questions

```csharp
var quiz = new QuizManager();

// Show available categories
chatDisplay.AppendText(QuizManager.FormatCategoryMenu());

// Start a category quiz
string firstQuestion = quiz.Start(QuizCategory.Phishing, questionCount: 5);

// Start a random mixed quiz
string firstQuestion = quiz.Start();  // null = all categories

// Answer and record result when finished
var (feedback, finished) = quiz.Answer(userInput);
if (finished)
    LeaderboardManager.RecordResult(user.Name, quiz.CurrentScore, quiz.TotalQuestions,
                                    quiz.CurrentCategory?.ToString() ?? "General");
```

---

## 2. Leaderboard

```csharp
// Show global top 10
chatDisplay.AppendText(LeaderboardManager.FormatLeaderboard());

// Show a player's history
chatDisplay.AppendText(LeaderboardManager.FormatPlayerHistory(user.Name));
```

---

## 3. Task Reminders (wire into MainForm)

**Add a `NotifyIcon` to MainForm in the Designer**, then in `MainForm.Load`:

```csharp
private TaskManager _taskManager = new TaskManager();

protected override void OnLoad(EventArgs e)
{
    base.OnLoad(e);

    // Wire up reminder notification to your chat display
    ReminderService.ReminderDue += task =>
    {
        chatDisplay.AppendText($"\n⏰ REMINDER: {task.Title} — {task.Description}\n");
    };

    ReminderService.Start(notifyIcon1, _taskManager, pollIntervalMs: 30_000);
}

protected override void OnFormClosing(FormClosingEventArgs e)
{
    ReminderService.Stop();
    base.OnFormClosing(e);
}
```

**Creating a task with a reminder:**

```csharp
_taskManager.AddTask("Review firewall rules", "Check inbound rules on main server",
                     reminderDate: DateTime.Now.AddHours(2));
```

---

## 4. User Profile Persistence

```csharp
// On startup / after user provides name
UserProfile profile = UserProfileManager.Load(userName);

// Track activity
UserProfileManager.RecordQuestion();
UserProfileManager.RecordTopicViewed("Phishing");
UserProfileManager.RecordQuizResult(score: 8, total: 10, category: "Passwords");

// Display profile
chatDisplay.AppendText(UserProfileManager.FormatProfile());
```

---

## 5. Chat Export

```csharp
// Instantiate once per session (e.g. in MainForm)
private ChatExportService _chat = new ChatExportService();

// Log every message
_chat.Add("User", userInput);
_chat.Add("Bot", botReply);

// Export — triggered by user command or menu item
string path = _chat.SaveToFile(ChatExportService.ExportFormat.Html,
                               UserProfileManager.Current);
chatDisplay.AppendText($"Chat saved to: {path}");

// Quick session stats
chatDisplay.AppendText(_chat.FormatSessionStats());
```

---

## Suggested Chat Commands to Handle in MainForm

| User types | Action |
|---|---|
| `quiz` | `quiz.Start()` — random mixed quiz |
| `quiz phishing` | `quiz.Start(QuizCategory.Phishing)` |
| `categories` | `QuizManager.FormatCategoryMenu()` |
| `leaderboard` | `LeaderboardManager.FormatLeaderboard()` |
| `my scores` | `LeaderboardManager.FormatPlayerHistory(name)` |
| `profile` | `UserProfileManager.FormatProfile()` |
| `tasks` | `_taskManager.FormatTaskList()` |
| `add task <title>` | Parse and call `_taskManager.AddTask(...)` |
| `complete task <id>` | `_taskManager.CompleteTask(id)` |
| `export chat` | `_chat.SaveToFile(ExportFormat.Html, profile)` |
| `stats` | `_chat.FormatSessionStats()` |

---

## NuGet Packages Required

The existing project already uses `MySqlConnector`. No new packages are needed.
All new features use only `System.*` BCL APIs + WinForms (already referenced).
