using Vanguard.DataCollector.Models;
using Vanguard.DataCollector.Parsers;

namespace Vanguard.UnitTests.Features.DataCollector;

public class NoticiasAgricolasCommodityParserTests
{
    private readonly NoticiasAgricolasCommodityParser _parser = new();

    [Fact]
    public void Parse_BoiGordo_DeveIgnorarBezerroNovilhaEVaca()
    {
        var html = string.Concat(
            Cotacao("Boi Gordo - Indicador Esalq/B3", "28/12/2026", "396,00", "0,20%"),
            Cotacao("Boi Gordo - Média SP a prazo", "28/12/2026", "400,67", "0,22%"),
            Cotacao("Bezerro Esalq/BM&F Bovespa - MS", "28/12/2026", "3.702,54", "0,23%"),
            Cotacao("Novilha - Indicador Esalq/B3", "28/12/2026", "350,00", "0,10%"),
            Cotacao("Vaca Gorda - Indicador Esalq/B3", "28/12/2026", "370,00", "0,15%"));

        var prices = _parser.Parse(html, Fonte("Boi-Gordo")).ToList();

        Assert.Equal(2, prices.Count);
        Assert.Equal(new[] { 396.00m, 400.67m }, prices.Select(price => price.PriceBrl));
        Assert.All(prices, price =>
        {
            Assert.Equal("Boi-Gordo", price.Commodity);
            Assert.Equal("Arroba (@)", price.Unit);
            Assert.Equal(new DateTime(2026, 12, 28, 0, 0, 0, DateTimeKind.Utc), price.ReferenceDate);
        });
        Assert.Equal(new decimal?[] { 0.20m, 0.22m },
            prices.Select(price => price.DailyVariationPercent));
    }

    [Fact]
    public void Parse_Soja_DeveAceitarSomenteTitulosDeSoja()
    {
        var html = string.Concat(
            Cotacao("Soja - Indicador ESALQ/B3 - Paranaguá", "28/12/2026", "159,44", "-0,75%"),
            Cotacao("Soja - Cepea/Esalq - Paraná", "28/12/2026", "155,81", "0,00%"),
            Cotacao("Milho - Indicador Esalq/B3", "28/12/2026", "65,88", "-0,06%"));

        var prices = _parser.Parse(html, Fonte("Soja")).ToList();

        Assert.Equal(2, prices.Count);
        Assert.Equal(new[] { 159.44m, 155.81m }, prices.Select(price => price.PriceBrl));
        Assert.All(prices, price => Assert.Equal("Saca 60kg", price.Unit));
    }

    [Fact]
    public void Parse_Feijao_DeveReconhecerTituloComAcento()
    {
        var html = Cotacao(
            "Feijão Carioca - Indicador Esalq",
            "28/12/2026",
            "250,00",
            "1,00%");

        var price = Assert.Single(_parser.Parse(html, Fonte("Feijao")));

        Assert.Equal(250.00m, price.PriceBrl);
    }

    [Fact]
    public void Parse_NovaFonte_DeveUsarTermosConfiguradosSemAlterarParser()
    {
        var source = new CommoditySource
        {
            SourceKey = "NoticiasAgricolas",
            Commodity = "Cafe",
            Unit = "Saca 60kg",
            AcceptedTitleTerms = new[] { "café arábica", "cafe arabica" }
        };
        var html = string.Concat(
            Cotacao("Café Arábica - Indicador Cepea/Esalq", "28/12/2026", "2.100,00", "0,50%"),
            Cotacao("Café Robusta - Indicador Cepea/Esalq", "28/12/2026", "1.500,00", "0,30%"));

        var price = Assert.Single(_parser.Parse(html, source));

        Assert.Equal("Cafe", price.Commodity);
        Assert.Equal(2100.00m, price.PriceBrl);
    }

    [Fact]
    public void Parse_TabelaSemDataNaPrimeiraColuna_DeveIgnorar()
    {
        var html = """
            <div class="cotacao">
              <h2><a>Boi Gordo - Mercado Físico</a></h2>
              <table><tbody>
                <tr><td>São Paulo</td><td>396,00</td><td>0,20%</td></tr>
              </tbody></table>
            </div>
            """;

        Assert.Empty(_parser.Parse(html, Fonte("Boi-Gordo")));
    }

    private static CommoditySource Fonte(string commodity) =>
        CommoditySourceCatalog.Sources.Single(source => source.Commodity == commodity);

    private static string Cotacao(
        string title,
        string date,
        string price,
        string variation) =>
        $$"""
        <div class="cotacao">
          <h2><a>{{title}}</a></h2>
          <table><tbody>
            <tr><td>{{date}}</td><td>{{price}}</td><td>{{variation}}</td></tr>
          </tbody></table>
        </div>
        """;
}
