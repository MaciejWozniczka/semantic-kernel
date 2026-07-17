namespace Chat.Plugins;

/// <summary>
/// Udostępnia funkcję pobierającą kurs waluty z API NBP.
/// </summary>
public class GetNbpCurrencyRate
{
    /// <summary>
    /// Pobiera średni kurs wskazanej waluty dla podanej daty.
    /// </summary>
    /// <param name="currency">Kod waluty, na przykład EUR lub USD.</param>
    /// <param name="date">Data, dla której ma zostać pobrany kurs.</param>
    /// <returns>Kurs waluty zapisany z czterema miejscami po przecinku.</returns>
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

    /// <summary>
    /// Reprezentuje odpowiedź API NBP z listą kursów.
    /// </summary>
    private sealed class NbpExchangeRateResponse
    {
        public List<NbpRate> Rates { get; init; } = [];
    }

    /// <summary>
    /// Reprezentuje pojedynczy kurs zwrócony przez API NBP.
    /// </summary>
    private sealed class NbpRate
    {
        public decimal Mid { get; init; }
    }
}
