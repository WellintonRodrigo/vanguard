using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Vanguard.Application.Features.Weather.DTOs;
using Vanguard.Application.Interfaces;


namespace Vanguard.Infrastructure.ExternalService.OpenMeteo
{
    public class OpenMeteoWeatherProvider : IWeatherProvider
    {
        private readonly HttpClient _httpClient;

        public OpenMeteoWeatherProvider(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<WeatherDto> GetWeatherAsync(double latitude, double longitude, string location)
        {
            var url =
            $"https://api.open-meteo.com/v1/forecast?latitude={latitude.ToString(CultureInfo.InvariantCulture)}" +
            $"&longitude={longitude.ToString(CultureInfo.InvariantCulture)}" +
            $"&current=temperature_2m,precipitation";

            var response = await _httpClient.GetAsync(url) ;
            
            //response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();

            var result = JsonSerializer.Deserialize<OpenMeteoResponseDto>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (result?.Current is null)
                throw new InvalidOperationException($"Não foi possível mapear os dados climáticos da Open-Meteo. JSON recebido: {json}");
            
            return new WeatherDto
            {
                Location = location,
                Temperature = result.Current.Temperature2m,
                // WeatherDto.Rain guarda a precipitação total da hora anterior.
                Rain = result.Current.Precipitation,
                Date = result.Current.Time
            };

        }

        public async Task<WeatherForecastDto> GetWeatherForecastAsync(double latitude, double longitude, string location, int forecastDays = 7)
        {
            var url = $"https://api.open-meteo.com/v1/forecast?latitude={latitude.ToString(CultureInfo.InvariantCulture)}&longitude={longitude.ToString(CultureInfo.InvariantCulture)}&daily=precipitation_sum,temperature_2m_max,temperature_2m_min&forecast_days={forecastDays}&timezone=America%2FSao_Paulo";

            var response = await _httpClient.GetAsync(url);
            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException($"Erro ao obter previsão: {json}");

            var result = JsonSerializer.Deserialize<OpenMeteoForecastResponseDto>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            var dailyList = new List<DailyWeatherDto>();

            if (result?.Daily?.Time != null && result.Daily.Time.Count > 0)
            {
                for (int i = 0; i < result.Daily.Time.Count; i++)
                {
                    dailyList.Add(new DailyWeatherDto
                    {
                        Date = DateTime.Parse(result.Daily.Time[i]),
                        PrecipitationSum = result.Daily.PrecipitationSum[i],
                        TemperatureMax = result.Daily.TemperatureMax[i],
                        TemperatureMin = result.Daily.TemperatureMin[i]
                    });
                }
            }

            return new WeatherForecastDto
            {
                Location = location,
                DailyForecasts = dailyList // 👈 Garante que a lista vai preenchida e nunca nula!
            };
        }

        public class OpenMeteoForecastResponseDto
        {
            [JsonPropertyName("daily")]
            public OpenMeteoDailyDto? Daily { get; set; }
        }

        public class OpenMeteoDailyDto
        {
            [JsonPropertyName("time")]
            public List<string> Time { get; set; } = [];

            [JsonPropertyName("precipitation_sum")]
            public List<decimal> PrecipitationSum { get; set; } = [];

            [JsonPropertyName("temperature_2m_max")]
            public List<decimal> TemperatureMax { get; set; } = [];

            [JsonPropertyName("temperature_2m_min")]
            public List<decimal> TemperatureMin { get; set; } = [];
        }
    }
}
