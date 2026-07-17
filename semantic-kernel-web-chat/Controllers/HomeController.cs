namespace Chat.Controllers;

public class HomeController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        var model = new ChatModel(systemMessage: "You are a friendly AI chatbot that helps users answers questions. Always format response using markdown");
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Chat(
        [FromForm]      ChatModel model,
        [FromServices]  Kernel kernel,
        [FromServices]  PromptExecutionSettings promptSettings)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var chatService = kernel.GetRequiredService<IChatCompletionService>();

        model.ChatHistory.AddUserMessage(model.Prompt!);
        var history = new ChatHistory(model.ChatHistory);

        var response = await chatService.GetChatMessageContentAsync(history,promptSettings,kernel);

        model.ChatHistory.Add(response);
        model.Prompt = string.Empty;

        return PartialView("ChatHistoryPartialView", model);

    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
