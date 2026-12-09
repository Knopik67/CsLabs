using Newtonsoft.Json;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Xml;

namespace sem_1_lab_05_save_manager;

public class SaveEntry
{
    public string Name { get; set; } = string.Empty;
    public string File { get; set; } = string.Empty;
    public string UpdatedAt { get; set; } = string.Empty;
}

public class Position
{
    public double X { get; set; }
    public double Y { get; set; }
}

public class SavedData
{
    public string Character { get; set; } = string.Empty;
    public string Map { get; set; } = string.Empty;
    public Position Position { get; set; } = new Position();
    public int Health { get; set; }
    public List<string> Inventory { get; set; } = new List<string>();
}

public class Program
{
    private const string IndexFileName = "index.json";
    private const string SavesFolderName = "saves";
    private const string BackupsFolderName = "backups";
    private const string TimestampFormat = "yyyy-MM-ddTHH:mm:ss";
    private static readonly UTF8Encoding Utf8WithoutBom = new UTF8Encoding(false);

    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        Directory.CreateDirectory(SavesFolderName);
        Directory.CreateDirectory(BackupsFolderName);

        List<SaveEntry>? entries = LoadIndex(IndexFileName);
        if (entries == null)
        {
            return;
        }

        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("=== Менеджер сохранений ===");
            Console.WriteLine("1. Показать список сохранений.");
            Console.WriteLine("2. Посмотреть данные сохранения.");
            Console.WriteLine("3. Изменить данные персонажа и записать их обратно.");
            Console.WriteLine("4. Создать резервную копию.");
            Console.WriteLine("5. Восстановить резервную копию.");
            Console.WriteLine("6. Удалить сохранение.");
            Console.WriteLine("7. Выйти.");
            Console.Write("Выберите пункт: ");

            string? choice = Console.ReadLine()?.Trim();
            Console.WriteLine();

            switch (choice)
            {
                case "1":
                    PrintIndex(entries);
                    break;

                case "2":
                    HandleViewSave(entries);
                    break;

                case "3":
                    HandleEditSave(entries);
                    break;

                case "4":
                    HandleCreateBackup(entries);
                    break;

                case "5":
                    HandleRestoreBackup(entries);
                    break;

                case "6":
                    HandleDeleteSave(entries);
                    break;

                case "7":
                    return;

                default:
                    Console.WriteLine("Неизвестный пункт меню. Введите число от 1 до 7.");
                    break;
            }
        }
    }

    public static List<SaveEntry>? LoadIndex(string indexPath)
    {
        if (!File.Exists(indexPath))
        {
            Console.WriteLine($"Ошибка: файл индекса '{indexPath}' не найден.");
            return null;
        }

        try
        {
            string json = File.ReadAllText(indexPath, Encoding.UTF8);
            List<SaveEntry>? entries = JsonConvert.DeserializeObject<List<SaveEntry>>(json);
            if (entries == null)
            {
                Console.WriteLine($"Ошибка: некорректный формат JSON в файле '{indexPath}'.");
                return null;
            }

            return entries;
        }
        catch (Newtonsoft.Json.JsonException ex)
        {
            Console.WriteLine($"Ошибка чтения JSON в '{indexPath}': {ex.Message}");
            return null;
        }
        catch (IOException ex)
        {
            Console.WriteLine($"Ошибка доступа к файлу '{indexPath}': {ex.Message}");
            return null;
        }
    }

    public static SavedData? LoadSave(string savesDirectory, SaveEntry entry)
    {
        string savePath = Path.Combine(savesDirectory, entry.File);
        if (!File.Exists(savePath))
        {
            Console.WriteLine($"Файл сохранения '{entry.Name}' ({savePath}) не найден.");
            return null;
        }

        try
        {
            string json = File.ReadAllText(savePath, Encoding.UTF8);
            SavedData? data = JsonConvert.DeserializeObject<SavedData>(json);
            if (data == null)
            {
                Console.WriteLine($"Файл сохранения '{entry.Name}' ({savePath}) содержит некорректный JSON.");
                return null;
            }

            data.Position ??= new Position();
            data.Inventory ??= new List<string>();
            return data;
        }
        catch (Newtonsoft.Json.JsonException ex)
        {
            Console.WriteLine($"Ошибка JSON в сохранении '{entry.Name}' ({savePath}): {ex.Message}");
            return null;
        }
        catch (IOException ex)
        {
            Console.WriteLine($"Ошибка чтения сохранения '{entry.Name}' ({savePath}): {ex.Message}");
            return null;
        }
    }

    public static void PrintSave(SaveEntry entry, SavedData save)
    {
        Console.WriteLine($"Сохранение: {entry.Name} (файл: {entry.File}, обновлено: {entry.UpdatedAt})");
        Console.WriteLine($"Персонаж: {save.Character}");
        Console.WriteLine($"Карта: {save.Map}");
        Console.WriteLine($"Координаты: X = {save.Position.X}, Y = {save.Position.Y}");
        Console.WriteLine($"Здоровье: {save.Health}");

        string items = save.Inventory.Count > 0
            ? string.Join(", ", save.Inventory)
            : "(пусто)";
        Console.WriteLine($"Инвентарь: {items}");
    }

    public static SaveEntry? FindByName(List<SaveEntry> entries, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        for (int i = 0; i < entries.Count; i++)
        {
            if (string.Equals(entries[i].Name, name.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return entries[i];
            }
        }

        return null;
    }

    public static void SaveGame(string savesDirectory, SaveEntry entry, SavedData save)
    {
        Directory.CreateDirectory(savesDirectory);
        string savePath = Path.Combine(savesDirectory, entry.File);
        string json = JsonConvert.SerializeObject(save, Newtonsoft.Json.Formatting.Indented);
        File.WriteAllText(savePath, json, Utf8WithoutBom);
    }

    public static void SaveIndex(string indexPath, List<SaveEntry> entries)
    {
        string json = JsonConvert.SerializeObject(entries, Newtonsoft.Json.Formatting.Indented);
        File.WriteAllText(indexPath, json, Utf8WithoutBom);
    }

    public static void CreateBackup(string savesDirectory, string backupsDirectory, SaveEntry entry)
    {
        string sourcePath = Path.Combine(savesDirectory, entry.File);
        if (!File.Exists(sourcePath))
        {
            Console.WriteLine($"Не удалось создать резервную копию: файл '{sourcePath}' не найден.");
            return;
        }

        Directory.CreateDirectory(backupsDirectory);
        string backupPath = Path.Combine(backupsDirectory, entry.File);
        File.Copy(sourcePath, backupPath, overwrite: true);
        Console.WriteLine($"Резервная копия для '{entry.Name}' сохранена в '{backupPath}'.");
    }

    public static void RestoreBackup(string savesDirectory, string backupsDirectory, SaveEntry entry)
    {
        string backupPath = Path.Combine(backupsDirectory, entry.File);
        if (!File.Exists(backupPath))
        {
            Console.WriteLine($"Резервная копия для '{entry.Name}' не найдена. Ничего не изменено.");
            return;
        }

        Directory.CreateDirectory(savesDirectory);
        string targetPath = Path.Combine(savesDirectory, entry.File);
        File.Copy(backupPath, targetPath, overwrite: true);
        entry.UpdatedAt = DateTime.Now.ToString(TimestampFormat, CultureInfo.InvariantCulture);
        SaveIndex(IndexFileName, entries: new List<SaveEntry> { entry });
        Console.WriteLine($"Сохранение '{entry.Name}' восстановлено из резервной копии.");
    }

    public static void DeleteSave(string savesDirectory, string indexPath, List<SaveEntry> entries, SaveEntry entry)
    {
        string savePath = Path.Combine(savesDirectory, entry.File);
        if (File.Exists(savePath))
        {
            File.Delete(savePath);
            Console.WriteLine($"Файл '{savePath}' удалён.");
        }
        else
        {
            Console.WriteLine($"Файл '{savePath}' не найден. Запись всё равно будет удалена из индекса.");
        }

        entries.Remove(entry);
        SaveIndex(indexPath, entries);
        Console.WriteLine($"Запись '{entry.Name}' удалена из индекса.");
    }

    private static void PrintIndex(List<SaveEntry> entries)
    {
        if (entries.Count == 0)
        {
            Console.WriteLine("Список сохранений пуст.");
            return;
        }

        for (int i = 0; i < entries.Count; i++)
        {
            SaveEntry item = entries[i];
            Console.WriteLine($"{i + 1}. {item.Name} -> {item.File} (обновлено: {item.UpdatedAt})");
        }
    }

    private static SaveEntry? PromptEntryByName(List<SaveEntry> entries)
    {
        Console.Write("Введите имя сохранения: ");
        string? name = Console.ReadLine();
        SaveEntry? entry = FindByName(entries, name ?? string.Empty);

        if (entry == null)
        {
            Console.WriteLine("Сохранение с таким именем не найдено.");
        }

        return entry;
    }

    private static void HandleViewSave(List<SaveEntry> entries)
    {
        SaveEntry? entry = PromptEntryByName(entries);
        if (entry == null)
        {
            return;
        }

        SavedData? save = LoadSave(SavesFolderName, entry);
        if (save != null)
        {
            Console.WriteLine();
            PrintSave(entry, save);
        }
    }

    private static void HandleEditSave(List<SaveEntry> entries)
    {
        SaveEntry? entry = PromptEntryByName(entries);
        if (entry == null)
        {
            return;
        }

        SavedData? save = LoadSave(SavesFolderName, entry);
        if (save == null)
        {
            return;
        }

        Console.Write($"Карта [{save.Map}] (Enter — оставить без изменений): ");
        string? mapInput = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(mapInput))
        {
            save.Map = mapInput.Trim();
        }

        Console.Write($"Координата X [{save.Position.X}] (Enter — без изменений): ");
        string? xInput = Console.ReadLine()?.Trim();
        if (!string.IsNullOrEmpty(xInput))
        {
            if (double.TryParse(xInput, NumberStyles.Float, CultureInfo.InvariantCulture, out double xVal) ||
                double.TryParse(xInput, NumberStyles.Float, CultureInfo.CurrentCulture, out xVal))
            {
                save.Position.X = xVal;
            }
            else
            {
                Console.WriteLine("Некорректное число для X — оставлено прежнее значение.");
            }
        }

        Console.Write($"Координата Y [{save.Position.Y}] (Enter — без изменений): ");
        string? yInput = Console.ReadLine()?.Trim();
        if (!string.IsNullOrEmpty(yInput))
        {
            if (double.TryParse(yInput, NumberStyles.Float, CultureInfo.InvariantCulture, out double yVal) ||
                double.TryParse(yInput, NumberStyles.Float, CultureInfo.CurrentCulture, out yVal))
            {
                save.Position.Y = yVal;
            }
            else
            {
                Console.WriteLine("Некорректное число для Y — оставлено прежнее значение.");
            }
        }

        Console.Write($"Здоровье [{save.Health}] (Enter — без изменений): ");
        string? hpInput = Console.ReadLine()?.Trim();
        if (!string.IsNullOrEmpty(hpInput))
        {
            if (int.TryParse(hpInput, out int hpVal))
            {
                save.Health = hpVal;
            }
            else
            {
                Console.WriteLine("Некорректное здоровье — оставлено прежнее значение.");
            }
        }

        string currentInventory = string.Join(", ", save.Inventory);
        Console.Write($"Инвентарь через запятую [{currentInventory}] (Enter — без изменений): ");
        string? invInput = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(invInput))
        {
            List<string> updatedInventory = new List<string>();
            string[] parts = invInput.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                string item = parts[i].Trim();
                if (item.Length > 0)
                {
                    updatedInventory.Add(item);
                }
            }
            save.Inventory = updatedInventory;
        }

        SaveGame(SavesFolderName, entry, save);
        entry.UpdatedAt = DateTime.Now.ToString(TimestampFormat, CultureInfo.InvariantCulture);
        SaveIndex(IndexFileName, entries);
        Console.WriteLine("Сохранение и индекс обновлены.");
    }

    private static void HandleCreateBackup(List<SaveEntry> entries)
    {
        SaveEntry? entry = PromptEntryByName(entries);
        if (entry != null)
        {
            CreateBackup(SavesFolderName, BackupsFolderName, entry);
        }
    }

    private static void HandleRestoreBackup(List<SaveEntry> entries)
    {
        SaveEntry? entry = PromptEntryByName(entries);
        if (entry == null)
        {
            return;
        }

        string backupPath = Path.Combine(BackupsFolderName, entry.File);
        if (!File.Exists(backupPath))
        {
            Console.WriteLine($"Резервная копия для '{entry.Name}' не найдена. Ничего не изменено.");
            return;
        }

        Directory.CreateDirectory(SavesFolderName);
        string targetPath = Path.Combine(SavesFolderName, entry.File);
        File.Copy(backupPath, targetPath, overwrite: true);
        entry.UpdatedAt = DateTime.Now.ToString(TimestampFormat, CultureInfo.InvariantCulture);
        SaveIndex(IndexFileName, entries);
        Console.WriteLine($"Сохранение '{entry.Name}' восстановлено из резервной копии.");
    }

    private static void HandleDeleteSave(List<SaveEntry> entries)
    {
        SaveEntry? entry = PromptEntryByName(entries);
        if (entry != null)
        {
            DeleteSave(SavesFolderName, IndexFileName, entries, entry);
        }
    }
}