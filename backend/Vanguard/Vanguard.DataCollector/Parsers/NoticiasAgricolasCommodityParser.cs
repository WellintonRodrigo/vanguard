using HtmlAgilityPack;
using System.Globalization;
using System.Text;
using Vanguard.DataCollector.Models;
using Vanguard.Domain.Entities;
using Vanguard.DataCollector.Helpers;
using Vanguard.DataCollector.Normalizers;

namespace Vanguard.DataCollector.Parsers
{
    // pega o HTML da página de cotações do site e extrai a data e o preço da commodity.
    public class NoticiasAgricolasCommodityParser
    {
        public IReadOnlyCollection<CommodityPrice> Parse(
            string html,
            CommoditySource source)
        {

            var document = new HtmlDocument();
            document.LoadHtml(html);

            var prices = new List<CommodityPrice>();

            var cotacoes = document.DocumentNode
                .SelectNodes("//div[contains(@class, 'cotacao')]");

            if (cotacoes is null)
                return prices;

            foreach (var cotacao in cotacoes)
            {
                var title = TextHelper.Clean(
                    cotacao.SelectSingleNode(".//h2/a")?.InnerText ?? string.Empty);
               
                var commodity = source.Commodity;

                if (string.IsNullOrWhiteSpace(title) ||
                    !TitleMatchesSource(title, source))
                {
                    continue;
                }

                var market = MarketNormalizer.Normalize(title, commodity);

                var table = cotacao.SelectSingleNode(".//table");

                var firstRow = table?
                    .SelectSingleNode(".//tbody/tr");

                var columns = firstRow?
                    .SelectNodes("./td");
                
                if (columns is null || columns.Count < 3)
                    continue;

                var dateText = TextHelper.Clean(columns[0].InnerText);
                var priceText = TextHelper.Clean(columns[1].InnerText);
                var variationText = TextHelper.Clean(columns[2].InnerText);

                if (!DateTime.TryParseExact(
                        dateText,
                        "dd/MM/yyyy",
                        new CultureInfo("pt-BR"),
                        DateTimeStyles.None,
                        out var referenceDate))
                {
                    continue;
                }

                
                if (!BrazilianNumberParser.TryParseDecimal(priceText, out var priceBrl)) 
                {
                    Console.WriteLine($"ERRO AO CONVERTER PREÇO: '{priceText}'");
                    continue;
                }
                    

                decimal? dailyVariation = BrazilianNumberParser.TryParseDecimal(
                    variationText,
                    out var parsedVariation)
                        ? parsedVariation
                        : null;

                prices.Add(new CommodityPrice
                {
                    Source = source.SourceKey,
                    Commodity = commodity,
                    Market = market,
                    Unit = source.Unit,
                    PriceBrl = priceBrl,
                    PriceUsd = null,
                    DailyVariationPercent = dailyVariation,
                    MonthlyVariationPercent = null,
                    ReferenceDate = DateTime.SpecifyKind(referenceDate.Date, DateTimeKind.Utc),
                    CollectedAt = DateTime.UtcNow
                });
            }

            return prices;
        }

        private static bool TitleMatchesSource(string title, CommoditySource source)
        {
            var normalizedTitle = $" {NormalizeForComparison(title)} ";
            var acceptedTerms = source.AcceptedTitleTerms.Count > 0
                ? source.AcceptedTitleTerms
                : new[] { source.Commodity };

            return acceptedTerms
                .Select(NormalizeForComparison)
                .Where(term => term.Length > 0)
                .Any(term => normalizedTitle.Contains(
                    $" {term} ",
                    StringComparison.Ordinal));
        }

        private static string NormalizeForComparison(string value)
        {
            var decomposed = value.Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(decomposed.Length);

            foreach (var character in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(character) ==
                    UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }

                builder.Append(char.IsLetterOrDigit(character)
                    ? char.ToLowerInvariant(character)
                    : ' ');
            }

            return TextHelper.Clean(builder.ToString());
        }
    }
}
