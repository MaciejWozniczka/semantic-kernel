namespace Chat.Controllers;

/// <summary>
/// Obsługuje ekran główny i przebieg rozmowy w czacie.
/// </summary>
public class HomeController : Controller
{
    private const string SystemMessage = """
        You are a friendly AI chatbot that helps users answers questions. Always format response using markdown.
        Choose tools carefully:
        - Use the NBP tool only for fiat currency exchange rates from the Polish National Bank, for ISO currency codes like EUR, USD, GBP or CHF.
        - Never use the NBP tool for stock tickers, company symbols, ETFs, crypto, commodities, or market quotes.
        - For stock prices, company tickers, market quotes, finance lookups, web search, or current public information such as "CDR today", prefer SerpApi tools.
        """;

    /// <summary>
    /// Wyświetla stronę startową czatu.
    /// </summary>
    /// <returns>Widok główny czatu.</returns>
    [HttpGet]
    public IActionResult Index()
    {
        var model = new ChatModel(systemMessage: SystemMessage);
        return View(model);
    }

    /// <summary>
    /// Przetwarza wiadomość użytkownika i zwraca zaktualizowaną historię rozmowy.
    /// </summary>
    /// <param name="model">Model czatu przesłany z formularza.</param>
    /// <param name="kernel">Instancja Semantic Kernel.</param>
    /// <param name="promptSettings">Ustawienia wykonania promptu.</param>
    /// <returns>Widok częściowy z historią rozmowy.</returns>
    [HttpPost]
    public async Task<IActionResult> Chat(
        [FromForm] ChatModel model,
        [FromServices] Kernel kernel,
        [FromServices] PromptExecutionSettings promptSettings)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var chatService = kernel.GetRequiredService<IChatCompletionService>();

        model.ChatHistory.AddUserMessage(model.Prompt!);
        var history = new ChatHistory(model.ChatHistory);

        var response = await chatService.GetChatMessageContentAsync(history, promptSettings, kernel);

        model.ChatHistory.Add(response);
        model.Prompt = string.Empty;

        return PartialView("ChatHistoryPartialView", model);
    }

    /// <summary>
    /// Wyświetla widok błędu dla bieżącego żądania.
    /// </summary>
    /// <returns>Widok błędu.</returns>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
