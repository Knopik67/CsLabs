using System.Globalization;

namespace sem_1_lab_03_report_generator
{
    public class Program
    {
        static void Main()
        {
            string[] lines = File.ReadAllLines("event_server.log");
            string report = BuildReport(lines);
            Console.WriteLine(report);
        }

        public static string BuildReport(string[] lines)
        {
            const string startMarker = "Событие началось: Восстание Ледяного Пламени";
            const string endMarker = "Событие \"Восстание Ледяного Пламени\" закрыто";

            bool insideEvent = false;
            string formattedDate = "";
            string winner = "";
            string winnerPoints = "";
            string eventItem = "";
            string consolationReward = "";
            int warningsCount = 0;
            int errorsCount = 0;

            string bestPlayer = "";
            int maxKills = -1;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];

                if (!insideEvent)
                {
                    if (line.Contains(startMarker))
                    {
                        insideEvent = true;

                        if (line.Length >= 10)
                        {
                            string datePart = line.Substring(0, 10);
                            DateTime parsedDate = DateTime.ParseExact(
                                datePart,
                                "yyyy-MM-dd",
                                CultureInfo.InvariantCulture);
                            formattedDate = parsedDate.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
                        }
                    }

                    continue;
                }

                if (line.Contains("[Warning]"))
                {
                    warningsCount++;
                }

                if (line.Contains("[Error]"))
                {
                    errorsCount++;
                }

                if (line.Contains("[Reward]"))
                {
                    if (line.Contains("объявлены победителями события"))
                    {
                        winner = ExtractWinnerBeforePhrase(line, " объявлены победителями события");
                    }
                    else if (line.Contains("получили ") && line.Contains(" очков события") && !line.Contains("утешительную награду:"))
                    {
                        winnerPoints = ExtractBetween(line, "получили ", " очков события");
                    }
                    else if (line.Contains("утешительную награду:"))
                    {
                        string rawReward = ExtractAfter(line, "утешительную награду:");
                        if (rawReward.EndsWith(" события"))
                        {
                            rawReward = rawReward.Substring(0, rawReward.Length - " события".Length).Trim();
                        }
                        consolationReward = rawReward;
                    }
                }

                if (line.Contains("[Loot]") && line.Contains("получили ивентовый предмет:"))
                {
                    eventItem = ExtractAfter(line, "получили ивентовый предмет:");
                }

                if (line.Contains("Игрок ") && line.Contains(" победил ") && line.Contains(" врагов"))
                {
                    string playerName = ExtractBetween(line, "Игрок ", " победил ");
                    string killsText = ExtractBetween(line, " победил ", " врагов");

                    if (int.TryParse(killsText, out int kills) && kills > maxKills)
                    {
                        maxKills = kills;
                        bestPlayer = playerName;
                    }
                }

                if (line.Contains(endMarker))
                {
                    break;
                }
            }

            string report =
                "# Итоги события: Восстание Ледяного Пламени\n\n" +
                $"Дата: {formattedDate}\n" +
                $"Победитель: {winner}\n" +
                $"Очки победителя: {winnerPoints}\n" +
                $"Ивентовый предмет: {eventItem}\n" +
                $"Утешительная награда Железных волков: {consolationReward}\n" +
                $"Предупреждений во время события: {warningsCount}\n" +
                $"Ошибок во время события: {errorsCount}";

            if (maxKills >= 0)
            {
                report += $"\nЛучший игрок: {bestPlayer} ({maxKills} побед)";
            }

            return report;
        }

        private static string ExtractWinnerBeforePhrase(string line, string phraseBeforeWinner)
        {
            int endIdx = line.IndexOf(phraseBeforeWinner, StringComparison.Ordinal);
            if (endIdx <= 0)
            {
                return "";
            }

            int lastBracketIdx = line.LastIndexOf(']', endIdx);
            int startIdx = lastBracketIdx >= 0 ? lastBracketIdx + 1 : 0;

            return line.Substring(startIdx, endIdx - startIdx).Trim();
        }

        private static string ExtractAfter(string line, string marker)
        {
            int idx = line.IndexOf(marker, StringComparison.Ordinal);
            if (idx < 0)
            {
                return "";
            }

            return line.Substring(idx + marker.Length).Trim();
        }

        private static string ExtractBetween(string line, string startMarker, string endMarker)
        {
            int startIdx = line.IndexOf(startMarker, StringComparison.Ordinal);
            if (startIdx < 0)
            {
                return "";
            }

            int valueStart = startIdx + startMarker.Length;
            int endIdx = line.IndexOf(endMarker, valueStart, StringComparison.Ordinal);
            if (endIdx < 0)
            {
                return "";
            }

            return line.Substring(valueStart, endIdx - valueStart).Trim();
        }
    }
}