namespace sem_1_lab_00_player_profile;

class Program
{
    static void Main()
    {
        Console.WriteLine("╓                                                                                 ╖");
        Console.WriteLine("║ Привет, новичок! Добро пожаловать в игру, давай настроим твой игровой профиль:) ║");
        Console.WriteLine("╙                                                                                 ╜");
        Console.Write("Введите свой никнейм: ");
        string name = Console.ReadLine();
        Console.Write("Отлично, теперь введи возраст персонажа: ");
        int age = int.Parse(Console.ReadLine());
        Console.Write("Круто! Думаю тебе стоит выбрать класс: ");
        string Class = Console.ReadLine();
        Console.Write("Замечательно! А какой у тебя уровень?: ");
        int level = int.Parse(Console.ReadLine());
        Console.Write("Расскажи немножко о себе: ");
        string bio = Console.ReadLine();
        Console.WriteLine("╒═════════════════════════════════════╕");
        Console.WriteLine("            Твой профиль:              ");
        Console.WriteLine($"Имя: {name}");
        Console.WriteLine($"Возраст: {age}");
        Console.WriteLine($"Класс: {Class}");
        Console.WriteLine($"Уровень: {level}");
        Console.WriteLine($"Биография: {bio}");
        Console.WriteLine("           Приятной игры!              ");
        Console.WriteLine("╘═════════════════════════════════════╛");
    }
}