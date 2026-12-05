namespace sem_1_lab_01_server_monitoring;

class Program
{
    static void Main()
    {
        Console.WriteLine("▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬");
        Console.WriteLine("     Подождите, идёт загрузка сервера...     ");
        Console.WriteLine("▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬▬");
        Console.Write("Введите пароль: ");
        Console.ReadLine();
        Console.WriteLine("══════════════════════════════════════════════");
        Console.WriteLine("             < Добро Пожаловать! >            ");
        Console.WriteLine("══════════════════════════════════════════════");
        Console.WriteLine("Необходимо ввести данные о сервере");
        Console.Write("Когда сервер был запущен в последний раз?(DD.MM): ");
        string data = Console.ReadLine();
        Console.Write("Сколько игроков на сервере?: ");
        string players = Console.ReadLine();
        Console.Write("Какой пинг у сервера на данный момент?: ");
        string ping = Console.ReadLine();
        Console.Write("Запустить сервер?(Y/N): ");
        string start = Console.ReadLine();
        Console.WriteLine("╔════════════════════════════════════════╗");
        Console.WriteLine("             Статус сервера:              ");
        Console.WriteLine($"Запущен: {start}                          ");
        Console.WriteLine($"Ping: {ping} ms                           ");
        Console.WriteLine($"Количество игроков: {players}             ");
        Console.WriteLine($"Последний запуск сервера: {data}          ");
        Console.WriteLine("╚════════════════════════════════════════╝");
    }
}
