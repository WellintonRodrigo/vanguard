namespace Vanguard.DataCollector.Models
{
    public class CommoditySourceCatalog
    {
        public static IReadOnlyCollection<CommoditySource> Sources =>
            new List<CommoditySource>
            {
                new()
                {
                    SourceKey ="NoticiasAgricolas",
                    Commodity = "Soja",
                    AcceptedTitleTerms = new[] { "soja" },
                    Url ="https://www.noticiasagricolas.com.br/cotacoes/soja",
                    Unit = "Saca 60kg",
                    IsEnabled = true,
                },

                new()
                {
                    SourceKey = "NoticiasAgricolas",
                    Commodity = "Milho",
                    AcceptedTitleTerms = new[] { "milho" },
                    Url = "https://www.noticiasagricolas.com.br/cotacoes/milho",
                    Unit = "Saca 60kg",
                    IsEnabled = true
                },

                new()
                {
                    SourceKey = "NoticiasAgricolas",
                    Commodity = "Arroz",
                    AcceptedTitleTerms = new[] { "arroz" },
                    Url = "https://www.noticiasagricolas.com.br/cotacoes/arroz",
                    Unit = "Saca 50kg",
                    IsEnabled = true
                 },
             new()
               {
                 SourceKey = "NoticiasAgricolas",
                 Commodity = "Feijao",
                 AcceptedTitleTerms = new[] { "feijão", "feijao" },
                 Url = "https://www.noticiasagricolas.com.br/cotacoes/feijao",
                Unit = "Saca 60kg",
                IsEnabled = false
                },
             new()
             
             {
                 SourceKey = "NoticiasAgricolas",
                 Commodity = "Boi-Gordo",
                 AcceptedTitleTerms = new[] { "boi gordo" },
                 Url = "https://www.noticiasagricolas.com.br/cotacoes/boi-gordo",
                Unit = "Arroba (@)",
                IsEnabled = true
             }

            };
    }
}
