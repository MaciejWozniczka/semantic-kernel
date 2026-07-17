namespace Chat.Plugins;

/// <summary>
/// Udostępnia funkcję pobierającą kurs waluty z API NBP.
/// </summary>
public class GetNbpCurrencyRate
{
    private static readonly HashSet<string> SupportedCurrencyCodes =
    [
        "AUD", "BGN", "BRL", "CAD", "CHF", "CLP", "CNY", "CZK", "DKK", "EUR",
        "GBP", "HKD", "HUF", "IDR", "ILS", "INR", "ISK", "JPY", "KRW", "MXN",
        "MYR", "NOK", "NZD", "PHP", "RON", "SEK", "SGD", "THB", "TRY", "UAH",
        "USD", "XDR", "ZAR"
    ];

    /// <summary>
    /// Pobiera średni kurs wskazanej waluty dla podanej daty.
    /// </summary>
    /// <param name="currency">Kod waluty, na przykład EUR lub USD.</param>
    /// <param name="date">Data, dla której ma zostać pobrany kurs.</param>
    /// <returns>Kurs waluty zapisany z czterema miejscami po przecinku.</returns>
    [KernelFunction("get_nbp_currency_rate")]
    [Description("Get a fiat currency exchange rate from the Polish National Bank for ISO currency codes like EUR, USD, GBP or CHF. Use only for currencies, never for stock tickers, company symbols, ETFs, crypto, or market prices like CDR, AAPL, BTC.")]
    [return: Description("fiat currency exchange rate formatted as X.XXXX")]
    public async Task<string> GetCurrencyRate(string currency, DateTime date)
    {
        const string table = "A";
        string normalizedCurrency = currency.Trim().ToUpperInvariant();

        if (!SupportedCurrencyCodes.Contains(normalizedCurrency))
        {
            throw new InvalidOperationException(
                $"NBP supports only fiat ISO currency codes such as EUR, USD, GBP or CHF. '{normalizedCurrency}' is not a supported fiat currency code, so use a market/search tool instead.");
        }

        var response = await "https://api.nbp.pl/api"
            .AppendPathSegments("exchangerates", "rates", table, normalizedCurrency.ToLowerInvariant(), date.ToString("yyyy-MM-dd"))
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
