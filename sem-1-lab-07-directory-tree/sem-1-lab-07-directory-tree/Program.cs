using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

public sealed class DirectoryNode
{
    public DirectoryNode(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Имя каталога не может быть пустым.", nameof(name));
        }

        Name = name;
    }

    public string Name { get; }

    public List<DirectoryNode> Children { get; } = new();
}

public static class TreeBuilder
{
    public static DirectoryNode Build(IEnumerable<string> lines)
    {
        if (lines == null)
        {
            throw new ArgumentNullException(nameof(lines));
        }

        var normalizedLines = new List<string>();
        foreach (string rawLine in lines)
        {
            if (rawLine == null)
            {
                continue;
            }

            string trimmed = rawLine.Trim();
            if (!string.IsNullOrWhiteSpace(trimmed))
            {
                normalizedLines.Add(trimmed);
            }
        }

        if (normalizedLines.Count == 0)
        {
            throw new InvalidDataException("Описание дерева пусто.");
        }

        string rootToken = normalizedLines[0];
        if (rootToken.StartsWith("BEGIN ", StringComparison.OrdinalIgnoreCase) ||
            rootToken.Equals("END", StringComparison.OrdinalIgnoreCase))
        {
            throw new FormatException($"Ожидалось имя корневого каталога в первой строке, получено: '{rootToken}'.");
        }

        var root = new DirectoryNode(rootToken);
        int lineIndex = 1;

        // Для корневого узла закрывающий END в файле не требуется: читаем до конца списка строк
        ParseChildren(normalizedLines, ref lineIndex, root, depth: 1, requireClosingEnd: false);

        if (lineIndex < normalizedLines.Count)
        {
            throw new FormatException(
                $"Лишний 'END' или неразобранная строка в позиции {lineIndex + 1}: '{normalizedLines[lineIndex]}'.");
        }

        return root;
    }

    private static void ParseChildren(
        List<string> lines,
        ref int lineIndex,
        DirectoryNode parent,
        int depth,
        bool requireClosingEnd)
    {
        while (lineIndex < lines.Count)
        {
            string currentLine = lines[lineIndex];

            if (currentLine.Equals("END", StringComparison.OrdinalIgnoreCase))
            {
                if (!requireClosingEnd)
                {
                    return;
                }

                lineIndex++;
                return;
            }

            if (currentLine.StartsWith("BEGIN ", StringComparison.OrdinalIgnoreCase))
            {
                string childName = currentLine.Substring("BEGIN ".Length).Trim();
                if (string.IsNullOrWhiteSpace(childName))
                {
                    throw new FormatException($"Пустое имя каталога после BEGIN в строке {lineIndex + 1}.");
                }

                var child = new DirectoryNode(childName);
                parent.Children.Add(child);

                lineIndex++;
                ParseChildren(lines, ref lineIndex, child, depth + 1, requireClosingEnd: true);
            }
            else
            {
                throw new FormatException(
                    $"Неожиданная строка '{currentLine}' на уровне глубины {depth} (строка {lineIndex + 1}).");
            }
        }

        if (requireClosingEnd)
        {
            throw new FormatException($"Не найден закрывающий 'END' для каталога '{parent.Name}' (глубина {depth}).");
        }
    }

    public static string Render(DirectoryNode root)
    {
        if (root == null)
        {
            throw new ArgumentNullException(nameof(root));
        }

        var sb = new StringBuilder();
        sb.AppendLine(root.Name);

        for (int i = 0; i < root.Children.Count; i++)
        {
            bool isLast = i == root.Children.Count - 1;
            AppendNodeTree(sb, root.Children[i], indent: string.Empty, isLast: isLast);
        }

        return sb.ToString().TrimEnd();
    }

    private static void AppendNodeTree(StringBuilder sb, DirectoryNode node, string indent, bool isLast)
    {
        string connector = isLast ? "└── " : "├── ";
        sb.AppendLine($"{indent}{connector}{node.Name}");

        string childIndent = indent + (isLast ? "    " : "│   ");
        for (int i = 0; i < node.Children.Count; i++)
        {
            bool childIsLast = i == node.Children.Count - 1;
            AppendNodeTree(sb, node.Children[i], childIndent, childIsLast);
        }
    }
}

internal class Program
{
    private static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;

        string filePath = "tree.txt";
        if (!File.Exists(filePath))
        {
            Console.WriteLine($"Файл '{filePath}' не найден.");
            return;
        }

        try
        {
            string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
            DirectoryNode root = TreeBuilder.Build(lines);
            Console.WriteLine(TreeBuilder.Render(root));
        }
        catch (Exception ex) when (ex is IOException or FormatException or InvalidDataException or ArgumentException)
        {
            Console.WriteLine($"Ошибка при разборе дерева каталогов: {ex.Message}");
        }
    }
}