using System.Net.Http; //для отправки HTTP запросов
using System.Text.Json;  //для разбора JSON-ответов.
using Telegram.Bot; //для работы с библиотекой Telegram.Bot.
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

class Program
{
    static string token = "7771133119:AAGOjqN9BVqmEDkQUeIchq3Gwlbr_ekdSrE"; // токен бота
    static HttpClient http = new HttpClient(); // один HttpClient на всё приложение

    static async Task Main()
    {
        var bot = new TelegramBotClient(token); //создаем клиент для работы с Telegram API, используя токен.

        using var cts = new CancellationTokenSource(); //токен для остановки получения обновлений при желании.
        var receiverOptions = new ReceiverOptions
        {
            AllowedUpdates = Array.Empty<UpdateType>()
        }; //разрешить все типы обновлений 

        bot.StartReceiving(HandleUpdateAsync, HandleErrorAsync, receiverOptions, cts.Token);
        //bot.StartReceiving(...) — запускаем бота. В параметры передаются:

        //HandleUpdateAsync — функция - обработчик входящих обновлений.
        //HandleErrorAsync — обработчик ошибок.
        //receiverOptions — опции получения.
        //cts.Token — токен отмены.

        var me = await bot.GetMe(cts.Token); 
        Console.ReadLine(); //Console.ReadLine() — чтобы приложение не закрывалось — ждём Enter.
    }

    static async Task HandleUpdateAsync(ITelegramBotClient bot, Update update, CancellationToken token) //Обработчик сообщений
                                                                                                        //update — объект, который Telegram присылает при новом событии (сообщение, нажатие кнопки, изменение чата и т.п.).                                                 
    {
        if (update.Message is not { Text: { } text }) return;
        //проверка, что обновление содержит сообщение с текстом. Если нет — мы ничего не делаем
        var chatId = update.Message.Chat.Id; //идентификатор чата, куда нужно отправлять ответ
        text = text.Trim().ToLower();//убираем лишние пробелы и приводим к нижнему регистру, чтобы команды /USD 100 и /usd 100 работали одинаково.

        if (text.StartsWith("/usd"))
        {
            //если текст начинается с /usd, пытаемся взять вторую часть (/usd 100) и распарсить число.
            var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            //Split(' ') — разделяет текст по пробелам.
            ///usd 100 → ["/usd", "100"]Split(' ') — разделяет текст по пробелам.
            ///usd 100 → ["/usd", "100"]
            if (parts.Length < 2 || !double.TryParse(parts[1], out var amount)) //Проверяем, есть ли второе слово и можно ли его преобразовать в число. Если нет — бот пишет ошибку.
            {
                await bot.SendMessage(chatId, "Используй формат: /usd 100", token);
                return;
            }
            //если всё норм — вызываем ConvertCurrency("USD","RUB", amount) и отправляем результат.
            var result = await ConvertCurrency("USD", "RUB", amount);
            await bot.SendMessage(chatId, $"{amount} USD = {result:F2} RUB", token);
        }
        else if (text.StartsWith("/eur"))
        {
            var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2 || !double.TryParse(parts[1], out var amount))
            {
                await bot.SendMessage(chatId, "Используй формат: /eur 100", token);
                return;
            }

            var result = await ConvertCurrency("EUR", "RUB", amount);
            await bot.SendMessage(chatId, $"{amount} EUR = {result:F2} RUB", token);
        }
        else
        {
            await bot.SendMessage(chatId, "Примеры команд:\n/usd 100 — курс USD→RUB\n/eur 100 — курс EUR→RUB", token);
        }
    }

    static Task HandleErrorAsync(ITelegramBotClient bot, Exception exception, CancellationToken token)
    {
        Console.WriteLine($"Ошибка: {exception.Message}"); //Если что-то пошло не так — ошибка просто выводится в консоль.
        return Task.CompletedTask;
    }

    static async Task<double> ConvertCurrency(string from, string to, double amount)
    {
        try
        {
            var url = $"https://api.exchangerate.host/convert?from={from}&to={to}&amount={amount}&access_key=b73074b929b6b1158345116756e162f2";
            var json = await http.GetStringAsync(url);      

            using var doc = JsonDocument.Parse(json);
            Console.WriteLine(doc);
            var root = doc.RootElement;

            Console.WriteLine(root);

            if (root.TryGetProperty("success", out var successElem) && successElem.GetBoolean() &&
                root.TryGetProperty("result", out var resultElem))
            {
                return resultElem.GetDouble();
            }

            Console.WriteLine("Ошибка при получении курса: " + json);
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine("Исключение при конвертации: " + ex.Message);
            return 0;
        }
    }
}

// Расширение для удобной отправки сообщений
static class TelegramExtensions
{
    public static async Task SendMessage(this ITelegramBotClient bot, long chatId, string text, CancellationToken token)
    {
        await bot.SendMessage(chatId: chatId, text: text, cancellationToken: token);
    }
}

//Main()  Запускает бота
//HandleUpdateAsync	Реагирует на сообщения
//ConvertCurrency()	Запрашивает курс на сайте
//HandleErrorAsync	Ловит ошибки
//TelegramExtensions Упрощает отправку сообщений
