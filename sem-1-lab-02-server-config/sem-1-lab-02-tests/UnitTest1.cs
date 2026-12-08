using NUnit.Framework;
using sem_1_lab_02_server_config;

namespace sem_1_lab_02_server_config.Tests
{
    public class ServerConfigTests
    {
        [Test]
        public void CheckConfiguration_ValidConfigWithAntiCheat_StartsServer()
        {
            string result = Program.CheckConfiguration("MainServer", 25565, 50, true, 8, true);

            Assert.That(result, Is.EqualTo("Все критические проверки пройдены. Запускаем сервер MainServer на порту 25565..."));
        }

        [Test]
        public void CheckConfiguration_DisabledAntiCheatWithValidConfig_StillStartsServer()
        {
            string result = Program.CheckConfiguration("MainServer", 25565, 50, true, 8, false);

            Assert.That(result, Is.EqualTo("Все критические проверки пройдены. Запускаем сервер MainServer на порту 25565..."));
        }

        [Test]
        public void CheckConfiguration_InvalidPort_CancelsLaunch()
        {
            string result = Program.CheckConfiguration("MainServer", 70000, 50, true, 8, true);

            Assert.That(result, Is.EqualTo("Запуск сервера отменён из-за критических ошибок конфигурации."));
        }

        [Test]
        public void CheckConfiguration_InvalidRam_CancelsLaunch()
        {
            string result = Program.CheckConfiguration("MainServer", 25565, 50, false, 0, true);

            Assert.That(result, Is.EqualTo("Запуск сервера отменён из-за критических ошибок конфигурации."));
        }

        [Test]
        public void CheckConfiguration_PlayersOutOfRange_CancelsLaunch()
        {
            string result = Program.CheckConfiguration("MainServer", 25565, 1500, true, 8, true);

            Assert.That(result, Is.EqualTo("Запуск сервера отменён из-за критических ошибок конфигурации."));
        }

        [Test]
        public void CheckConfiguration_EmptyServerName_CancelsLaunch()
        {
            string result = Program.CheckConfiguration("   ", 25565, 50, true, 8, true);

            Assert.That(result, Is.EqualTo("Запуск сервера отменён из-за критических ошибок конфигурации."));
        }
    }
}