using System;
using System.IO;
using System.Text;

public readonly struct Position : IEquatable<Position>
{
    public Position(int x, int y)
    {
        X = x;
        Y = y;
    }

    public int X { get; }

    public int Y { get; }

    public bool Equals(Position other) => X == other.X && Y == other.Y;

    public override bool Equals(object? obj) => obj is Position other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(X, Y);

    public static bool operator ==(Position left, Position right) => left.Equals(right);

    public static bool operator !=(Position left, Position right) => !left.Equals(right);

    public override string ToString() => $"({X}, {Y})";
}

public readonly struct Cell : IEquatable<Cell>
{
    public const char WallSymbol = '#';
    public const char GroundSymbol = '.';
    public const char WaterSymbol = 'W';

    public Cell(char symbol)
    {
        if (symbol != WallSymbol && symbol != GroundSymbol && symbol != WaterSymbol)
        {
            throw new ArgumentException($"Неизвестный символ клетки: '{symbol}'.", nameof(symbol));
        }

        Symbol = symbol;
    }

    public char Symbol { get; }

    public bool IsWalkable => Symbol != WallSymbol;

    public bool Equals(Cell other) => Symbol == other.Symbol;

    public override bool Equals(object? obj) => obj is Cell other && Equals(other);

    public override int GetHashCode() => Symbol.GetHashCode();

    public static bool operator ==(Cell left, Cell right) => left.Equals(right);

    public static bool operator !=(Cell left, Cell right) => !left.Equals(right);

    public override string ToString() => Symbol.ToString();
}

public struct Player : IEquatable<Player>
{
    public Player(Position position)
    {
        Position = position;
    }

    public Position Position { get; set; }

    public bool Equals(Player other) => Position.Equals(other.Position);

    public override bool Equals(object? obj) => obj is Player other && Equals(other);

    public override int GetHashCode() => Position.GetHashCode();

    public static bool operator ==(Player left, Player right) => left.Equals(right);

    public static bool operator !=(Player left, Player right) => !left.Equals(right);
}

public sealed class MapSnapshot
{
    internal MapSnapshot(int width, int height, Cell[,] cells, Player player, bool hasPlayer)
    {
        Width = width;
        Height = height;
        Cells = cells;
        Player = player;
        HasPlayer = hasPlayer;
    }

    public int Width { get; }

    public int Height { get; }

    public Cell[,] Cells { get; }

    public Player Player { get; }

    public Position PlayerPosition => Player.Position;

    public bool HasPlayer { get; }
}

public sealed class Map
{
    private Cell[,] _cells;
    private Player _player;
    private bool _hasPlayer;

    public Map(int width, int height, char defaultSymbol = Cell.GroundSymbol)
    {
        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Ширина карты должна быть больше нуля.");
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height), "Высота карты должна быть больше нуля.");
        }

        Width = width;
        Height = height;
        _cells = new Cell[height, width];

        Cell defaultCell = new Cell(defaultSymbol);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                _cells[y, x] = defaultCell;
            }
        }
    }

    public int Width { get; private set; }

    public int Height { get; private set; }

    public Player Player => _player;

    public bool HasPlayer => _hasPlayer;

    public static Map Load(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Путь к файлу карты не может быть пустым.", nameof(filePath));
        }

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Файл карты '{filePath}' не найден.", filePath);
        }

        string[] rawLines = File.ReadAllLines(filePath, Encoding.UTF8);
        if (rawLines.Length == 0)
        {
            throw new InvalidDataException("Файл карты пуст.");
        }

        string[] dimensions = rawLines[0].Split('|', StringSplitOptions.TrimEntries);
        if (dimensions.Length != 2 ||
            !int.TryParse(dimensions[0], out int width) ||
            !int.TryParse(dimensions[1], out int height))
        {
            throw new FormatException($"Некорректный формат первой строки размеров: '{rawLines[0]}'.");
        }

        if (width <= 0 || height <= 0)
        {
            throw new InvalidDataException("Размеры карты должны быть положительными числами.");
        }

        if (rawLines.Length - 1 < height)
        {
            throw new InvalidDataException(
                $"Недостаточно строк для карты высотой {height} (доступно {rawLines.Length - 1}).");
        }

        var map = new Map(width, height, Cell.GroundSymbol);

        for (int y = 0; y < height; y++)
        {
            string line = rawLines[y + 1];
            if (line.Length != width)
            {
                throw new InvalidDataException(
                    $"Строка {y + 1} имеет длину {line.Length}, ожидалось {width}.");
            }

            for (int x = 0; x < width; x++)
            {
                char ch = line[x];
                if (ch == 'P')
                {
                    map._cells[y, x] = new Cell(Cell.GroundSymbol);
                    map.PlacePlayer(new Position(x, y));
                }
                else
                {
                    map._cells[y, x] = new Cell(ch);
                }
            }
        }

        return map;
    }

    public Cell GetCell(Position position)
    {
        ValidatePosition(position);
        return _cells[position.Y, position.X];
    }

    public void SetCell(Position position, char symbol)
    {
        ValidatePosition(position);
        _cells[position.Y, position.X] = new Cell(symbol);
    }

    public void PlacePlayer(Position position, bool allowOnWall = false)
    {
        ValidatePosition(position);

        if (!allowOnWall && !_cells[position.Y, position.X].IsWalkable)
        {
            throw new InvalidOperationException($"Нельзя разместить игрока на непроходимой клетке {position}.");
        }

        _player = new Player(position);
        _hasPlayer = true;
    }

    public void MovePlayer(Position newPosition, bool allowOnWall = false)
    {
        ValidatePosition(newPosition);

        if (!allowOnWall && !_cells[newPosition.Y, newPosition.X].IsWalkable)
        {
            throw new InvalidOperationException($"Нельзя переместить игрока на непроходимую клетку {newPosition}.");
        }

        _player = new Player(newPosition);
        _hasPlayer = true;
    }

    public MapSnapshot CreateSnapshot()
    {
        var copiedCells = new Cell[Height, Width];
        Array.Copy(_cells, copiedCells, _cells.Length);

        return new MapSnapshot(Width, Height, copiedCells, _player, _hasPlayer);
    }

    public void Restore(MapSnapshot snapshot)
    {
        if (snapshot == null)
        {
            throw new ArgumentNullException(nameof(snapshot));
        }

        Width = snapshot.Width;
        Height = snapshot.Height;

        _cells = new Cell[Height, Width];
        Array.Copy(snapshot.Cells, _cells, snapshot.Cells.Length);

        _player = snapshot.Player;
        _hasPlayer = snapshot.HasPlayer;
    }

    public string Render()
    {
        var sb = new StringBuilder();

        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                if (_hasPlayer && _player.Position.X == x && _player.Position.Y == y)
                {
                    sb.Append('P');
                }
                else
                {
                    sb.Append(_cells[y, x].Symbol);
                }
            }

            if (y < Height - 1)
            {
                sb.AppendLine();
            }
        }

        return sb.ToString();
    }

    private void ValidatePosition(Position position)
    {
        if (position.X < 0 || position.X >= Width || position.Y < 0 || position.Y >= Height)
        {
            throw new ArgumentOutOfRangeException(
                nameof(position),
                $"Координата {position} выходит за пределы карты {Width}x{Height}.");
        }
    }
}

internal class Program
{
    private static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;

        const string mapFile = "map.txt";
        if (!File.Exists(mapFile))
        {
            Console.WriteLine($"Файл '{mapFile}' не найден.");
            return;
        }

        Map map = Map.Load(mapFile);
        Console.WriteLine("Исходная карта:");
        Console.WriteLine(map.Render());
        Console.WriteLine($"Позиция игрока: {map.Player.Position}");

        MapSnapshot snapshot = map.CreateSnapshot();

        map.SetCell(new Position(1, 1), Cell.WaterSymbol);
        map.MovePlayer(new Position(2, 2));
        Console.WriteLine("\nПосле изменения клетки (1, 1) на 'W' и перемещения игрока в (2, 2):");
        Console.WriteLine(map.Render());
        Console.WriteLine($"Текущая позиция игрока: {map.Player.Position}");

        map.Restore(snapshot);
        Console.WriteLine("\nПосле восстановления снимка:");
        Console.WriteLine(map.Render());
        Console.WriteLine($"Восстановленная позиция игрока: {map.Player.Position}");
    }
}