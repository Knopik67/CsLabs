namespace sem_1_lab_02_server_config
{
    internal class Program
    {
        static void Main()
        {
            Console.WriteLine("Добро пожаловать на проверку конфигурации вашего сервера!");

            Console.Write("Введите название сервера: ");
            string? serverName = Console.ReadLine();

            Console.Write("Порт сервера (1–65535): ");
            int port = int.Parse(Console.ReadLine()!);

            Console.Write("Введите лимит игроков на сервере: ");
            int maxPlayers = int.Parse(Console.ReadLine()!);

            Console.Write("Сколько ОЗУ выделено на сервер (ГБ): ");
            string? inputGb = Console.ReadLine();
            bool isRamParsed = int.TryParse(inputGb, out int ramGb);

            Console.Write("Включен ли античит (y/n): ");
            string? antiCheatInput = Console.ReadLine();
            bool isAntiCheatEnabled = antiCheatInput?.Trim().ToLower() == "y";

            string result = CheckConfiguration(
                serverName,
                port,
                maxPlayers,
                isRamParsed,
                ramGb,
                isAntiCheatEnabled);

            Console.WriteLine(result);
        }

        public static string CheckConfiguration(
            string? serverName,
            int port,
            int maxPlayers,
            bool isRamParsed,
            int ramGb,
            bool isAntiCheatEnabled)
        {
            bool hasCriticalError = false;

            if (port < 1 || port > 65535)
            {
                Console.WriteLine("Порт должен быть в диапазоне от 1 до 65535. Запуск сервера из-за этого невозможен.");
                hasCriticalError = true;
            }

            if (!isRamParsed || ramGb <= 0)
            {
                Console.WriteLine("Некорректное значение ОЗУ. Укажите число больше 0 — запуск невозможен.");
                hasCriticalError = true;
            }

            if (maxPlayers <= 0 || maxPlayers > 1000)
            {
                Console.WriteLine("Максимальное количество игроков должно быть в диапазоне от 1 до 1000. Запуск сервера невозможен.");
                hasCriticalError = true;
            }

            if (string.IsNullOrWhiteSpace(serverName))
            {
                Console.WriteLine("Имя сервера не может быть пустым. Запуск сервера невозможен.");
                hasCriticalError = true;
            }

            if (!isAntiCheatEnabled)
            {
                Console.WriteLine("Предупреждение: античит выключен. Сервер запустится, но защита будет отключена.");
            }

            if (hasCriticalError)
            {
                return "Запуск сервера отменён из-за критических ошибок конфигурации.";
            }

            return $"Все критические проверки пройдены. Запускаем сервер {serverName} на порту {port}...";
        }
    }
}