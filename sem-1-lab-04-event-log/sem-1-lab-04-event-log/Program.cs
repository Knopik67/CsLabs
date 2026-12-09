using System.Globalization;
using System.Text;

namespace sem_1_lab_04_event_log;

public struct LogEntry
{
    public DateTime Timestamp;
    public string Level;
    public string Category;
    public string Message;
}

public class Program
{
    private const string TimestampFormat = "yyyy-MM-dd HH:mm:ss.fff";

    static void Main()
    {
        string[] lines = File.ReadAllLines("event_server.log");
        LogEntry[] entries = ParseLog(lines);

        Console.WriteLine($"Всего записей: {entries.Length}");
        Console.WriteLine($"Info: {CountByLevel(entries, "Info")}");
        Console.WriteLine($"Warning: {CountByLevel(entries, "Warning")}");
        Console.WriteLine($"Error: {CountByLevel(entries, "Error")}");
        Console.WriteLine($"Fatal: {CountByLevel(entries, "Fatal")}");
        Console.WriteLine($"Статус сервера: {GetServerStatus(entries)}");
    }

    public static LogEntry[] ParseLog(string[] lines)
    {
        if (lines == null || lines.Length == 0)
        {
            return Array.Empty<LogEntry>();
        }

        List<LogEntry> result = new List<LogEntry>(lines.Length);

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            if (TryParseLine(line, out LogEntry entry))
            {
                result.Add(entry);
            }
        }

        return result.ToArray();
    }

    public static LogEntry[] FilterByDate(LogEntry[] entries, DateTime date)
    {
        List<LogEntry> result = new List<LogEntry>();
        DateTime targetDate = date.Date;

        for (int i = 0; i < entries.Length; i++)
        {
            if (entries[i].Timestamp.Date == targetDate)
            {
                result.Add(entries[i]);
            }
        }

        return result.ToArray();
    }

    public static LogEntry[] FilterByLevel(LogEntry[] entries, string level)
    {
        List<LogEntry> result = new List<LogEntry>();

        for (int i = 0; i < entries.Length; i++)
        {
            if (string.Equals(entries[i].Level, level, StringComparison.OrdinalIgnoreCase))
            {
                result.Add(entries[i]);
            }
        }

        return result.ToArray();
    }

    public static LogEntry[] FilterByCategory(LogEntry[] entries, string category)
    {
        List<LogEntry> result = new List<LogEntry>();

        for (int i = 0; i < entries.Length; i++)
        {
            if (string.Equals(entries[i].Category, category, StringComparison.OrdinalIgnoreCase))
            {
                result.Add(entries[i]);
            }
        }

        return result.ToArray();
    }

    public static LogEntry[] Search(LogEntry[] entries, string text)
    {
        List<LogEntry> result = new List<LogEntry>();
        if (string.IsNullOrEmpty(text))
        {
            return result.ToArray();
        }

        for (int i = 0; i < entries.Length; i++)
        {
            string message = entries[i].Message ?? string.Empty;
            if (message.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                result.Add(entries[i]);
            }
        }

        return result.ToArray();
    }

    public static int CountByLevel(LogEntry[] entries, string level)
    {
        int count = 0;

        for (int i = 0; i < entries.Length; i++)
        {
            if (string.Equals(entries[i].Level, level, StringComparison.OrdinalIgnoreCase))
            {
                count++;
            }
        }

        return count;
    }

    public static string GetServerStatus(LogEntry[] entries)
    {
        bool hasErrorOrFatal = false;

        for (int i = 0; i < entries.Length; i++)
        {
            LogEntry entry = entries[i];

            if (string.Equals(entry.Level, "Fatal", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(entry.Category, "Server", StringComparison.OrdinalIgnoreCase))
            {
                return "КРИТИЧЕСКАЯ ОШИБКА: сервер остановлен";
            }

            if (string.Equals(entry.Level, "Error", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(entry.Level, "Fatal", StringComparison.OrdinalIgnoreCase))
            {
                hasErrorOrFatal = true;
            }
        }

        return hasErrorOrFatal
            ? "Есть ошибки: требуется проверка"
            : "Сервер работает штатно";
    }

    public static void ExportFiltered(string path, LogEntry[] entries)
    {
        string[] lines = new string[entries.Length];

        for (int i = 0; i < entries.Length; i++)
        {
            LogEntry e = entries[i];
            lines[i] = $"{e.Timestamp.ToString(TimestampFormat, CultureInfo.InvariantCulture)} [{e.Level}][{e.Category}] {e.Message}";
        }

        File.WriteAllLines(path, lines, new UTF8Encoding(false));
    }

    private static bool TryParseLine(string line, out LogEntry entry)
    {
        entry = default;

        if (line.Length < 26)
        {
            return false;
        }

        string timestampPart = line.Substring(0, 23);
        if (!DateTime.TryParseExact(
                timestampPart,
                TimestampFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime timestamp))
        {
            return false;
        }

        int levelStart = line.IndexOf('[', 23);
        int levelEnd = levelStart >= 0 ? line.IndexOf(']', levelStart + 1) : -1;
        if (levelStart < 0 || levelEnd < 0)
        {
            return false;
        }

        int categoryStart = line.IndexOf('[', levelEnd + 1);
        int categoryEnd = categoryStart >= 0 ? line.IndexOf(']', categoryStart + 1) : -1;
        if (categoryStart < 0 || categoryEnd < 0)
        {
            return false;
        }

        string level = line.Substring(levelStart + 1, levelEnd - levelStart - 1).Trim();
        string category = line.Substring(categoryStart + 1, categoryEnd - categoryStart - 1).Trim();
        string message = categoryEnd + 1 < line.Length
            ? line.Substring(categoryEnd + 1).TrimStart()
            : string.Empty;

        entry = new LogEntry
        {
            Timestamp = timestamp,
            Level = level,
            Category = category,
            Message = message
        };

        return true;
    }
}