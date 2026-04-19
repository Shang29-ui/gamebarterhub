using System;
using System.ComponentModel.DataAnnotations;

namespace SafeSkies.Models
{
    public class WeatherAlert
    {
        public int Id { get; set; }

        [Required]
        public string? Location { get; set; }
        public string? Severity { get; set; }
        public string? Message { get; set; }

        public DateTime Timestamp { get; set; } = DateTime.Now;
    }
}