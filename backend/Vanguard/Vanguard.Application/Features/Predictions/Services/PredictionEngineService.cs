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
            var result = ClimateImpactCalculator.CalculateCurrent(weather.Rain, priceVariation);
           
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

            var result = ClimateImpactCalculator.CalculateForecast(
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
    }
}
