using Vanguard.Application.Features.Predictions.Services;
using Vanguard.Domain.Enums;

namespace Vanguard.UnitTests.Features.Predictions;

public class ClimateImpactCalculatorTests
{
    [Theory]
    [InlineData(0.0, 0.0, "forecastLowRain", 30.0, 0.0, Trend.stable)]
    [InlineData(1.9, 0.0, "forecastLowRain", 30.0, 0.0, Trend.stable)]
    [InlineData(4.9, 0.0, "forecastLowRain", 30.0, 0.0, Trend.stable)]
    [InlineData(5.0, 0.0, "forecastStable", 35.0, 0.0, Trend.stable)]
    [InlineData(9.9, 0.0, "forecastStable", 35.0, 0.0, Trend.stable)]
    [InlineData(10.0, 0.0, "forecastModerateRain", 50.0, 3.0, Trend.up)]
    [InlineData(29.9, 0.0, "forecastModerateRain", 50.0, 3.0, Trend.up)]
    [InlineData(30.0, 0.0, "heavyRain", 85.0, 8.0, Trend.up)]
    [InlineData(30.0, 1.9, "heavyRain", 85.0, 8.0, Trend.up)]
    [InlineData(30.0, 2.0, "extremeCombinedRisk", 90.0, 10.0, Trend.up)]
    [InlineData(30.0, -2.0, "extremeCombinedRisk", 90.0, -10.0, Trend.down)]
    [InlineData(5.0, 3.0, "marketVolatility", 65.0, 5.0, Trend.up)]
    [InlineData(5.0, -3.0, "marketVolatility", 65.0, -5.0, Trend.down)]
    [InlineData(10.0, -3.0, "marketVolatility", 65.0, -5.0, Trend.down)]
    public void CalcularAtual_DeveRetornarCenarioEsperado(
        double precipitationLastHourMm,
        double priceVariation,
        string expectedInsightKey,
        double expectedProbability,
        double expectedEstimatedVariationPercent,
        Trend expectedTrend)
    {
        var result = ClimateImpactCalculator.CalculateCurrent(
            (decimal)precipitationLastHourMm,
            (decimal)priceVariation);

        Assert.Equal(
            new ClimateImpactResult(
                expectedInsightKey,
                expectedProbability,
                expectedEstimatedVariationPercent,
                expectedTrend),
            result);
    }

    [Theory]
    [InlineData(0.0, 0, "droughtRisk", 70.0, 5.0, Trend.up)]
    [InlineData(4.9, 0, "droughtRisk", 70.0, 5.0, Trend.up)]
    [InlineData(5.0, 0, "forecastStable", 35.0, 0.0, Trend.stable)]
    [InlineData(9.9, 0, "forecastStable", 35.0, 0.0, Trend.stable)]
    [InlineData(10.0, 0, "forecastModerateRain", 60.0, 4.0, Trend.up)]
    [InlineData(59.9, 0, "forecastModerateRain", 60.0, 4.0, Trend.up)]
    [InlineData(60.0, 0, "forecastHeavyRain", 88.0, 10.0, Trend.up)]
    [InlineData(10.0, 2, "forecastHeavyRain", 88.0, 10.0, Trend.up)]
    [InlineData(4.0, 2, "forecastHeavyRain", 88.0, 10.0, Trend.up)]
    public void CalcularPrevisao_DeveRetornarCenarioEsperado(
        double rainMm,
        int criticalRainDays,
        string expectedInsightKey,
        double expectedProbability,
        double expectedEstimatedVariationPercent,
        Trend expectedTrend)
    {
        var result = ClimateImpactCalculator.CalculateForecast(
            rainMm,
            criticalRainDays);

        Assert.Equal(
            new ClimateImpactResult(
                expectedInsightKey,
                expectedProbability,
                expectedEstimatedVariationPercent,
                expectedTrend),
            result);
    }
}
