using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

public enum ChartScale
{
    TenSeconds = 10,
    OneMinute = 60,
    FiveMinutes = 300
}

public static class Monitor
{
    public const int HistoryCapacity = 20;
    public const int ColumnCount = 20;
    public const int BarWidth = 20;

    public static string[] RenderGraph(int[] values, int maxValue = 100)
    {
        string[] columns = new string[ColumnCount];
        int[] window = new int[ColumnCount];

        if (values != null && values.Length > 0)
        {
            int take = Math.Min(values.Length, ColumnCount);
            int sourceStart = values.Length - take;
            int targetStart = ColumnCount - take;

            for (int i = 0; i < take; i++)
            {
                window[targetStart + i] = values[sourceStart + i];
            }
        }

        for (int col = 0; col < ColumnCount; col++)
        {
            int roundedValue = (int)Math.Round((double)window[col], MidpointRounding.AwayFromZero);
            int clamped = Math.Clamp(roundedValue, 0, maxValue);
            int filled = maxValue > 0
                ? (int)Math.Round((double)clamped / maxValue * BarWidth, MidpointRounding.AwayFromZero)
                : 0;
            filled = Math.Clamp(filled, 0, BarWidth);

            string bar = new string('#', filled) + new string('.', BarWidth - filled);
            columns[col] = $"[{col + 1,2}] {bar} {roundedValue,3}%";
        }

        return columns;
    }

    public static void AppendSample(int[] history, ref int count, int value)
    {
        if (history == null || history.Length == 0)
        {
            throw new ArgumentException("Массив истории не должен быть пустым.", nameof(history));
        }

        int size = history.Length;
        if (count < size)
        {
            history[count] = value;
            count++;
        }
        else
        {
            for (int i = 0; i < size - 1; i++)
            {
                history[i] = history[i + 1];
            }

            history[size - 1] = value;
        }
    }

    public static int[] GetActiveHistory(int[] history, int count)
    {
        if (history == null || count <= 0)
        {
            return Array.Empty<int>();
        }

        int actualCount = Math.Min(count, history.Length);
        int[] result = new int[actualCount];
        for (int i = 0; i < actualCount; i++)
        {
            result[i] = history[i];
        }

        return result;
    }

    public static int[] BuildScaledSeries(int[] history, int count, ChartScale scale, int outputLength = ColumnCount)
    {
        int[] result = new int[outputLength];
        if (history == null || history.Length == 0 || count <= 0 || outputLength <= 0)
        {
            return result;
        }

        int available = Math.Min(count, history.Length);
        int bucketSize = scale switch
        {
            ChartScale.TenSeconds => 1,
            ChartScale.OneMinute => 3,
            ChartScale.FiveMinutes => 5,
            _ => 1
        };

        int maxSamples = Math.Min(available, outputLength * bucketSize);
        int startIndex = available - maxSamples;

        for (int col = 0; col < outputLength; col++)
        {
            int colStart = startIndex + col * bucketSize;
            if (colStart >= available)
            {
                result[col] = 0;
                continue;
            }

            int colEnd = Math.Min(available, colStart + bucketSize);
            double sum = 0;
            int items = 0;

            for (int i = colStart; i < colEnd; i++)
            {
                sum += history[i];
                items++;
            }

            double avg = items > 0 ? sum / items : 0;
            result[col] = (int)Math.Round(avg, MidpointRounding.AwayFromZero);
        }

        return result;
    }

    public static void LoadMeasurements(
        string filePath,
        int[] cpuHistory,
        int[] ramHistory,
        int[] tempHistory,
        out int count)
    {
        count = 0;
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Файл не найден: {filePath}", filePath);
        }

        string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
        int ramCount = 0;
        int tempCount = 0;

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (string.IsNullOrEmpty(line))
            {
                continue;
            }

            string[] parts = line.Split('|');
            if (parts.Length != 3)
            {
                throw new FormatException($"Некорректная строка {i + 1}: '{line}'.");
            }

            int cpu = int.Parse(parts[0].Trim(), CultureInfo.InvariantCulture);
            int ram = int.Parse(parts[1].Trim(), CultureInfo.InvariantCulture);
            int temp = int.Parse(parts[2].Trim(), CultureInfo.InvariantCulture);

            AppendSample(cpuHistory, ref count, cpu);
            AppendSample(ramHistory, ref ramCount, ram);
            AppendSample(tempHistory, ref tempCount, temp);
        }
    }
}

internal class Program
{
    private static readonly object _syncRoot = new();
    private static readonly int[] _cpuHistory = new int[Monitor.HistoryCapacity];
    private static readonly int[] _ramHistory = new int[Monitor.HistoryCapacity];
    private static readonly int[] _tempHistory = new int[Monitor.HistoryCapacity];

    private static int _cpuCount;
    private static int _ramCount;
    private static int _tempCount;
    private static ChartScale _scale = ChartScale.TenSeconds;

    private static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        string measurementsPath = "measurements.txt";
        if (File.Exists(measurementsPath))
        {
            Monitor.LoadMeasurements(
                measurementsPath,
                _cpuHistory,
                _ramHistory,
                _tempHistory,
                out _cpuCount);
            _ramCount = _cpuCount;
            _tempCount = _cpuCount;
        }

        var monitor = new ServerMonitor();
        monitor.DataReceived += OnDataReceived;
        monitor.Start();

        RenderAll();

        while (true)
        {
            if (Console.KeyAvailable)
            {
                ConsoleKeyInfo key = Console.ReadKey(intercept: true);
                bool scaleChanged = false;

                if (key.Key == ConsoleKey.D1 || key.Key == ConsoleKey.NumPad1)
                {
                    _scale = ChartScale.TenSeconds;
                    scaleChanged = true;
                }
                else if (key.Key == ConsoleKey.D2 || key.Key == ConsoleKey.NumPad2)
                {
                    _scale = ChartScale.OneMinute;
                    scaleChanged = true;
                }
                else if (key.Key == ConsoleKey.D3 || key.Key == ConsoleKey.NumPad3)
                {
                    _scale = ChartScale.FiveMinutes;
                    scaleChanged = true;
                }
                else if (key.Key == ConsoleKey.Q || key.Key == ConsoleKey.Escape)
                {
                    break;
                }

                if (scaleChanged)
                {
                    RenderAll();
                }
            }

            Thread.Sleep(50);
        }

        monitor.Stop();
        monitor.DataReceived -= OnDataReceived;
    }

    private static void OnDataReceived(double cpu, double ram, double temperature)
    {
        int cpuRounded = (int)Math.Round(cpu, MidpointRounding.AwayFromZero);
        int ramRounded = (int)Math.Round(ram, MidpointRounding.AwayFromZero);
        int tempRounded = (int)Math.Round(temperature, MidpointRounding.AwayFromZero);

        lock (_syncRoot)
        {
            Monitor.AppendSample(_cpuHistory, ref _cpuCount, cpuRounded);
            Monitor.AppendSample(_ramHistory, ref _ramCount, ramRounded);
            Monitor.AppendSample(_tempHistory, ref _tempCount, tempRounded);
            RenderAll();
        }
    }

    private static void RenderAll()
    {
        lock (_syncRoot)
        {
            try
            {
                Console.Clear();
            }
            catch (IOException)
            {
            }

            string scaleText = _scale switch
            {
                ChartScale.TenSeconds => "10 сек / колонка",
                ChartScale.OneMinute => "1 мин / колонка",
                ChartScale.FiveMinutes => "5 мин / колонка",
                _ => "10 сек / колонка"
            };

            Console.WriteLine($"Мониторинг сервера в реальном времени | Масштаб: {scaleText}");
            Console.WriteLine("Клавиши: [1] 10 сек   [2] 1 мин   [3] 5 мин   [Q] Выход");
            Console.WriteLine();

            PrintMetricBlock("CPU (%)", Monitor.BuildScaledSeries(_cpuHistory, _cpuCount, _scale));
            PrintMetricBlock("RAM (%)", Monitor.BuildScaledSeries(_ramHistory, _ramCount, _scale));
            PrintMetricBlock("Temperature (°C)", Monitor.BuildScaledSeries(_tempHistory, _tempCount, _scale));
        }
    }

    private static void PrintMetricBlock(string title, int[] series)
    {
        Console.WriteLine($"--- {title} ---");
        string[] lines = Monitor.RenderGraph(series);
        for (int i = 0; i < lines.Length; i++)
        {
            Console.WriteLine(lines[i]);
        }
        Console.WriteLine();
    }
}