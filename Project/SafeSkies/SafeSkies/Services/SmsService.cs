using System.Net.Http;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace SafeSkies.Services
{
    public class SmsService
    {
        private const string ApiKey = "23a6ad84f29bd762afcd3ad9245846d4";
        private const string SenderName = "SafeSkies";

        public async Task SendSmsAsync(string mobileNumber, string message)
        {
            using var http = new HttpClient();
            var content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("apikey", ApiKey),
                new KeyValuePair<string, string>("number", mobileNumber),
                new KeyValuePair<string, string>("message", message),
                new KeyValuePair<string, string>("sendername", SenderName)
            });

            await http.PostAsync("https://api.semaphore.co/api/v4/messages", content);
        }

        public async Task SendBulkSmsAsync(List<string> mobileNumbers, string message)
        {
            foreach (var number in mobileNumbers)
            {
                await SendSmsAsync(number, message);
            }
        }
    }
}