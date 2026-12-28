using Vanguard.Domain.Enums;

namespace Vanguard.Application.Features.Predictions.Services
{
    public static class ClimateImpactCalculator
    {
        public static ClimateImpactResult CalculateForecast(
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

        public static ClimateImpactResult CalculateCurrent(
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
    }

    public sealed record ClimateImpactResult(
        string InsightKey,
        double Probability,
        double EstimatedVariationPercent,
        Trend Trend);
}
