namespace Chat.Plugins;

public class GetNbpCurrencyRate
{
    [KernelFunction("get_nbp_currency_rate")]
    [Description("Get currency rate from polish national bank")]
    [return: Description("currency rate formatted as X.XXXX")]
    public async Task<string> GetCurrencyRate(string currency, DateTime date)
    {
        const string table = "A";

        var response = await "https://api.nbp.pl/api"
            .AppendPathSegments("exchangerates", "rates", table, currency.ToLowerInvariant(), date.ToString("yyyy-MM-dd"))
            .SetQueryParam("format", "json")
            .GetJsonAsync<NbpExchangeRateResponse>();

        var rate = response.Rates.FirstOrDefault()?.Mid;
        if (rate is null)
        {
            throw new InvalidOperationException("NBP API returned no rate for the requested currency and date.");
        }

        return rate.Value.ToString("0.0000");
    }

    private sealed class NbpExchangeRateResponse
    {
        public List<NbpRate> Rates { get; init; } = [];
    }

    private sealed class NbpRate
    {
        public decimal Mid { get; init; }
    }
}
