using SafeSkies.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;

namespace SafeSkies.Services
{
    public class WeatherAlertSmsService
    {
        private readonly SmsService _smsService;
        private readonly UserManager<ApplicationUser> _userManager;

        public WeatherAlertSmsService(SmsService smsService, UserManager<ApplicationUser> userManager)
        {
            _smsService = smsService;
            _userManager = userManager;
        }

        public async Task NotifyUsersAsync(string location, string severity, string message)
        {
            // Only send for High and Medium severity
            if (severity != "High" && severity != "Medium") return;

            // Get all users with a mobile number
            var users = _userManager.Users
                .Where(u => u.MobileNumber != null && u.MobileNumber != string.Empty)
                .ToList();

            if (!users.Any()) return;

            var smsMessage = $"⚠️ SafeSkies Weather Alert\n" +
                             $"Severity: {severity}\n" +
                             $"Location: {location}\n" +
                             $"Details: {message}\n" +
                             $"Stay safe!";

            var numbers = users.Select(u => u.MobileNumber).ToList();
            await _smsService.SendBulkSmsAsync(numbers, smsMessage);
        }
    }
}