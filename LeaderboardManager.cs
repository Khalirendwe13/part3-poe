using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace CyberGuardBot
{
    public class LeaderboardEntry
    {
        public string PlayerName { get; set; } = "";
        public int Score { get; set; }
        public int TotalQuestions { get; set; }
        public double Percentage => TotalQuestions > 0 ? Math.Round((double)Score / TotalQuestions * 100, 1) : 0;
        public DateTime PlayedAt { get; set; } = DateTime.Now;
        public string Category { get; set; } = "General";
    }

    public static class LeaderboardManager
    {
        private static readonly string filePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "CyberGuardBot", "leaderboard.json");

        private static List<LeaderboardEntry> entries = new();

        static LeaderboardManager() => Load();

        private static void Load()
        {
            try
            {
                if (!File.Exists(filePath)) return;
                var json = File.ReadAllText(filePath);
                entries = JsonSerializer.Deserialize<List<LeaderboardEntry>>(json) ?? new();
            }
            catch { entries = new(); }
        }

        private static void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
                File.WriteAllText(filePath, JsonSerializer.Serialize(entries, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch { }
        }

        /// <summary>Records a completed quiz result to the leaderboard.</summary>
        public static void RecordResult(string playerName, int score, int total, string category = "General")
        {
            entries.Add(new LeaderboardEntry
            {
                PlayerName = playerName,
                Score = score,
                TotalQuestions = total,
                PlayedAt = DateTime.Now,
                Category = category
            });
            Save();
        }

        /// <summary>Returns top N entries sorted by percentage, then by date descending.</summary>
        public static List<LeaderboardEntry> GetTopEntries(int count = 10)
        {
            return entries
                .OrderByDescending(e => e.Percentage)
                .ThenByDescending(e => e.PlayedAt)
                .Take(count)
                .ToList();
        }

        /// <summary>Returns all entries for a specific player.</summary>
        public static List<LeaderboardEntry> GetPlayerHistory(string playerName)
        {
            return entries
                .Where(e => e.PlayerName.Equals(playerName, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(e => e.PlayedAt)
                .ToList();
        }

        /// <summary>Formats the leaderboard as a display string for the chat UI.</summary>
        public static string FormatLeaderboard(int count = 10)
        {
            var top = GetTopEntries(count);
            if (!top.Any()) return "No quiz scores recorded yet. Take a quiz to get on the board!";

            var lines = new List<string> { "🏆 CyberGuard Leaderboard\n" + new string('─', 40) };
            for (int i = 0; i < top.Count; i++)
            {
                var e = top[i];
                string medal = i switch { 0 => "🥇", 1 => "🥈", 2 => "🥉", _ => $"#{i + 1} " };
                lines.Add($"{medal} {e.PlayerName,-16} {e.Score}/{e.TotalQuestions}  ({e.Percentage}%)  [{e.Category}]  {e.PlayedAt:MM/dd HH:mm}");
            }
            return string.Join("\n", lines);
        }

        /// <summary>Formats a single player's history as a display string.</summary>
        public static string FormatPlayerHistory(string playerName)
        {
            var history = GetPlayerHistory(playerName);
            if (!history.Any()) return $"No quiz history found for '{playerName}'.";

            var best = history.MaxBy(e => e.Percentage)!;
            var avg = history.Average(e => e.Percentage);
            var lines = new List<string>
            {
                $"📊 Quiz History — {playerName}\n" + new string('─', 40),
                $"Games played: {history.Count}  |  Best: {best.Percentage}%  |  Avg: {Math.Round(avg, 1)}%\n"
            };
            foreach (var e in history)
                lines.Add($"  {e.PlayedAt:yyyy-MM-dd HH:mm}  {e.Score}/{e.TotalQuestions} ({e.Percentage}%)  [{e.Category}]");

            return string.Join("\n", lines);
        }
    }
}
