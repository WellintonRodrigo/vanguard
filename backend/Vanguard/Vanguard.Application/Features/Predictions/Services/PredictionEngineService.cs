using Vanguard.Application.Features.Insights;
using Vanguard.Application.Features.Predictions.DTOs;
using Vanguard.Application.Features.Weather.DTOs;
using Vanguard.Application.Interfaces;
using Vanguard.Domain.Entities;
using Vanguard.Domain.Enums;
using Vanguard.Domain.Interfaces;

namespace Vanguard.Application.Features.Predictions.Services
{
    public class PredictionEngineService
    {
        private readonly IWeatherProvider _weatherProvider;
        private readonly InsightTemplateService _insightTemplateService;
        private readonly IPredictionRepository _predictionRepository;
        private readonly ICommodityPriceRepository _commodityPriceRepository;
        public PredictionEngineService(
            IWeatherProvider weatherProvider,
            InsightTemplateService insightTemplateService,
            IPredictionRepository predictionRepository,
            ICommodityPriceRepository commodityPriceRepository
            )
        {
            _weatherProvider = weatherProvider; 
            _insightTemplateService = insightTemplateService;
            _predictionRepository = predictionRepository;
            _commodityPriceRepository = commodityPriceRepository;
        }

        public async Task<AgriculturePredictionResponseDto> AnalyzeAgricultureAsync(
            AgriculturePredictionRequestDto requestDto)
        {
            //BUSCAR CLIMA ATUAL
            var weather = await _weatherProvider.GetWeatherAsync(
                latitude: requestDto.Latitude,
                longitude: requestDto.Longitude,
                location: requestDto.Location);

            //BUSCAR COTAÇÃO DE COMMODITY
            var latestPrice = await _commodityPriceRepository.GetLatestByCommodityAsync(
                requestDto.Product);
            decimal priceVariation = latestPrice?.DailyVariationPercent ?? 0m;

            //CALCULAR HEURÍSTICA
            // weather.Rain é a precipitação total da hora anterior, não um acumulado diário.
            var result = CalculateCurrentClimateImpact(weather.Rain, priceVariation);
           
            //GERAR INSIGHTS
            var insight = _insightTemplateService.Generate(
                result.InsightKey,
                requestDto.Product,
                requestDto.Location);
           
            //CRIAR PREDICTION
            var prediction = new Prediction
            {
                TargetProduct = requestDto.Product,
                ImpactProbability = (decimal)result.Probability,
                Trend = result.Trend,
                EstimatedVariationPercent = (decimal)result.EstimatedVariationPercent,
                Insight = insight,
                PredictionDate = DateTime.UtcNow,
            };

            await _predictionRepository.CreateAsync(prediction);

            return new AgriculturePredictionResponseDto
            {
                Product = requestDto.Product,
                Location = requestDto.Location,
                ImpactProbability = (double)result.Probability,
                Trend = result.Trend.ToString(),
                EstimatedVariationPercent = (double)result.EstimatedVariationPercent,
                Insight = insight,
                PredictionDate = DateTime.UtcNow
            };
        }

        public async Task<AgriculturePredictionResponseDto> AnalyzeAgricultureForecastAsync(
            AgriculturePredictionRequestDto requestDto)
        {
            var forecast = await _weatherProvider.GetWeatherForecastAsync(
                latitude: requestDto.Latitude,
                longitude: requestDto.Longitude,
                location: requestDto.Location);

            var totalRain = forecast.DailyForecasts
                .Sum(day => day.PrecipitationSum);

            var criticalRainDays = forecast.DailyForecasts
                .Count(day => day.PrecipitationSum >= 20);

            var result = CalculateForecastImpact(
                (double)totalRain,
                criticalRainDays);

            var insight = _insightTemplateService.Generate(
                result.InsightKey,
                requestDto.Product,
                requestDto.Location);

            var prediction = new Prediction
            {
                TargetProduct = requestDto.Product,
                ImpactProbability = (decimal)result.Probability,
                Trend = result.Trend,
                EstimatedVariationPercent = (decimal)result.EstimatedVariationPercent,
                Insight = insight,
                PredictionDate = DateTime.UtcNow,
            };

           
           var dailyList = forecast?.DailyForecasts != null
     ? forecast.DailyForecasts.Select(d => new DailyWeatherDto
     {
         Date = d.Date,
         PrecipitationSum = d.PrecipitationSum,
         TemperatureMax = d.TemperatureMax,
         TemperatureMin = d.TemperatureMin
     }).ToList()
     : new List<DailyWeatherDto>();



            await _predictionRepository.CreateAsync(prediction);

            return new AgriculturePredictionResponseDto
            {
                Product = requestDto.Product,
                Location = requestDto.Location,
                ImpactProbability = (double)result.Probability,
                Trend = result.Trend.ToString(),
                EstimatedVariationPercent = (double)result.EstimatedVariationPercent,
                Insight = insight,
                PredictionDate = DateTime.UtcNow,

                TotalRainAccumulated = Math.Round(totalRain, 1),
                CriticalDaysCount = criticalRainDays,
                DailyForecasts = dailyList
                
                
            };
        }

        private static ClimateImpactResult CalculateForecastImpact(
            double rainMm,
            int criticalRainDays)
        {
            if (rainMm >= 60.0 || criticalRainDays >= 2)
            {
                return new ClimateImpactResult("forecastHeavyRain", 88.0, 10.0, Trend.up);
            }

            if (rainMm < 5.0)
            {
                return new ClimateImpactResult("droughtRisk", 70.0, 5.0, Trend.up);
            }

            if (rainMm >= 10.0)
            {
                return new ClimateImpactResult("forecastModerateRain", 60.0, 4.0, Trend.up);
            }

            return new ClimateImpactResult("forecastStable", 35.0, 0.0, Trend.stable);
        }

        private static ClimateImpactResult CalculateCurrentClimateImpact(
            decimal precipitationLastHourMm,
            decimal priceVariation = 0m)
        {
            double rainMm = (double)precipitationLastHourMm;
            double signedPriceVariation = (double)priceVariation;
            double priceVariationMagnitude = Math.Abs(signedPriceVariation);

            // Cenário 1: chuva extrema na última hora + volatilidade no preço.
            // A magnitude detecta a volatilidade; o sinal define a direção.
            if (rainMm >= 30.0 && priceVariationMagnitude >= 2.0)
            {
                return signedPriceVariation >= 0
                    ? new ClimateImpactResult("extremeCombinedRisk", 90.0, 10.0, Trend.up)
                    : new ClimateImpactResult("extremeCombinedRisk", 90.0, -10.0, Trend.down);
            }

            // Chuva alta precisa ser avaliada antes da chuva moderada.
            if (rainMm >= 30.0)
            {
                return new ClimateImpactResult("heavyRain", 85.0, 8.0, Trend.up);
            }

            // Volatilidade isolada no mercado, preservando alta ou queda.
            if (priceVariationMagnitude >= 3.0)
            {
                return signedPriceVariation >= 0
                    ? new ClimateImpactResult("marketVolatility", 65.0, 5.0, Trend.up)
                    : new ClimateImpactResult("marketVolatility", 65.0, -5.0, Trend.down);
            }

            // Chuva moderada na última hora.
            if (rainMm >= 10.0)
            {
                return new ClimateImpactResult("forecastModerateRain", 50.0, 3.0, Trend.up);
            }

            // Pouca ou nenhuma chuva na última hora não permite concluir seca.
            if (rainMm < 5.0)
            {
                return new ClimateImpactResult("forecastLowRain", 30.0, 0.0, Trend.stable);
            }

            return new ClimateImpactResult("forecastStable", 35.0, 0.0, Trend.stable);
        }

        // Tornado público para evitar erro de acessibilidade se usado fora desta classe
        public sealed record ClimateImpactResult(
            string InsightKey,
            double Probability,
            double EstimatedVariationPercent,
            Trend Trend);
    }
}
