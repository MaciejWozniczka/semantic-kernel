namespace Chat.Controllers;

/// <summary>
/// Obsługuje ekran główny i przebieg rozmowy w czacie.
/// </summary>
public class HomeController : Controller
{
    private static readonly string[] SmartHomeProductKeywords =
    [
        "smarthome pro hub",
        "smart home pro hub",
        "pro hub"
    ];

    private const string SystemMessage = """
        You are a friendly AI chatbot that helps users answers questions. Always format response using markdown.
        Choose tools carefully:
        - For questions about the SmartHome Pro Hub product, always use the search_smarthome_pro_hub tool before answering. Base the answer on the returned snippets and include the citation when it is available.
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
        [FromServices] PromptExecutionSettings promptSettings,
        [FromServices] SmartHomeProHubSearch smartHomeProHubSearch,
        [FromServices] IWebHostEnvironment environment)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (string.IsNullOrWhiteSpace(model.Prompt))
            return BadRequest("Prompt is required.");

        var chatService = kernel.GetRequiredService<IChatCompletionService>();
        var history = new ChatHistory(model.ChatHistory);
        var imagePath = await TryResolveImagePathAsync(model.Prompt, environment.ContentRootPath, model.ChatHistory, kernel);
        PromptExecutionSettings effectivePromptSettings = promptSettings;
        bool isSmartHomeQuestion = IsSmartHomeProductQuestion(model.Prompt!, model.ChatHistory);

        if (imagePath is not null)
        {
            byte[] imageBytes = await System.IO.File.ReadAllBytesAsync(imagePath);

            history.AddUserMessage([
                new TextContent(model.Prompt),
                new ImageContent(imageBytes, GetImageMimeType(imagePath))
            ]);

            model.ChatHistory.AddUserMessage($"{model.Prompt}{Environment.NewLine}[Image loaded from MCP file root: {Path.GetFileName(imagePath)}]");

            effectivePromptSettings = new OpenAIPromptExecutionSettings
            {
                Temperature = 0.75
            };
        }
        else
        {
            model.ChatHistory.AddUserMessage(model.Prompt!);

            if (isSmartHomeQuestion)
            {
                IList<SmartHomeProHubSearchResult> searchResults = await smartHomeProHubSearch.SearchAsync(model.Prompt!);
                history.AddUserMessage(BuildSmartHomeGroundedPrompt(model.Prompt!, searchResults));
                effectivePromptSettings = new OpenAIPromptExecutionSettings
                {
                    Temperature = 0.2
                };
            }
            else
            {
                history.AddUserMessage(model.Prompt!);
            }
        }

        var response = await chatService.GetChatMessageContentAsync(history, effectivePromptSettings, kernel);

        model.ChatHistory.Add(response);
        model.Prompt = string.Empty;

        return PartialView("ChatHistoryPartialView", model);
    }

    private static bool IsSmartHomeProductQuestion(string prompt, ChatHistory chatHistory)
    {
        if (ContainsSmartHomeKeyword(prompt))
        {
            return true;
        }

        return chatHistory
            .Reverse()
            .Take(4)
            .Any(message => !string.IsNullOrWhiteSpace(message.Content) && ContainsSmartHomeKeyword(message.Content));
    }

    private static bool ContainsSmartHomeKeyword(string content)
    {
        return SmartHomeProductKeywords.Any(keyword => content.Contains(keyword, StringComparison.OrdinalIgnoreCase));
    }

    private static string BuildSmartHomeGroundedPrompt(string prompt, IList<SmartHomeProHubSearchResult> searchResults)
    {
        var builder = new System.Text.StringBuilder();
        builder.AppendLine("Answer the user question using only the SmartHome Pro Hub knowledge base snippets below.");
        builder.AppendLine("If the answer is not present in the snippets, say that directly.");
        builder.AppendLine("Always include the most relevant citation.");
        builder.AppendLine();
        builder.AppendLine($"User question: {prompt}");
        builder.AppendLine();
        builder.AppendLine("Knowledge base snippets:");

        if (searchResults.Count == 0)
        {
            builder.AppendLine("- No matching snippets were found.");
            return builder.ToString();
        }

        for (int index = 0; index < searchResults.Count; index++)
        {
            SmartHomeProHubSearchResult result = searchResults[index];
            builder.AppendLine($"[{index + 1}] Citation: {result.Citation ?? "unknown"}");
            builder.AppendLine(result.Content ?? string.Empty);
            builder.AppendLine();
        }

        return builder.ToString();
    }

    private static async Task<string?> TryResolveImagePathAsync(string prompt, string contentRootPath, ChatHistory chatHistory, Kernel kernel)
    {
        if (!PromptRefersToImage(prompt))
        {
            return null;
        }

        string dataRoot = Path.Combine(contentRootPath, "Data");
        if (!Directory.Exists(dataRoot))
        {
            return null;
        }

        var candidateTokens = ExtractCandidatePaths(prompt).ToList();

        foreach (var candidate in candidateTokens)
        {
            string normalizedCandidate = candidate.Replace('/', Path.DirectorySeparatorChar)
                .Replace('\\', Path.DirectorySeparatorChar)
                .TrimStart(Path.DirectorySeparatorChar);

            string fullPath = Path.GetFullPath(Path.Combine(dataRoot, normalizedCandidate));
            if (!fullPath.StartsWith(dataRoot, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (System.IO.File.Exists(fullPath) && IsSupportedImageExtension(fullPath))
            {
                return fullPath;
            }
        }

        var availableImages = await TryGetAvailableImagesFromMcpAsync(kernel, dataRoot);

        if (availableImages.Count == 1 && RefersToPreviouslyMentionedImage(prompt, chatHistory))
        {
            return availableImages[0];
        }

        foreach (var image in availableImages)
        {
            string fileName = Path.GetFileName(image);
            string relativePath = Path.GetRelativePath(dataRoot, image).Replace('\\', '/');

            if (prompt.Contains(fileName, StringComparison.OrdinalIgnoreCase) ||
                prompt.Contains(relativePath, StringComparison.OrdinalIgnoreCase))
            {
                return image;
            }
        }

        return null;
    }

    private static async Task<List<string>> TryGetAvailableImagesFromMcpAsync(Kernel kernel, string dataRoot)
    {
        string[] candidateFunctions =
        [
            "directory_tree",
            "list_directory",
            "search_files"
        ];

        foreach (var functionName in candidateFunctions)
        {
            var function = TryGetKernelFunction(kernel, "FileSystem", functionName);
            if (function is null)
            {
                continue;
            }

            try
            {
                var arguments = BuildKernelArguments(functionName, dataRoot);
                var result = await kernel.InvokeAsync(function, arguments);
                var content = result.ToString();
                var images = ExtractImagePathsFromToolOutput(content, dataRoot);

                if (images.Count > 0)
                {
                    return images;
                }
            }
            catch
            {
                // Fall through to the next MCP tool shape or the local fallback.
            }
        }

        return Directory
            .EnumerateFiles(dataRoot, "*.*", SearchOption.AllDirectories)
            .Where(IsSupportedImageExtension)
            .ToList();
    }

    private static KernelFunction? TryGetKernelFunction(Kernel kernel, string pluginName, string functionName)
    {
        try
        {
            return kernel.Plugins.GetFunction(pluginName, functionName);
        }
        catch
        {
            return null;
        }
    }

    private static KernelArguments BuildKernelArguments(string functionName, string dataRoot)
    {
        return functionName switch
        {
            "search_files" => new KernelArguments
            {
                ["path"] = dataRoot,
                ["pattern"] = ".png"
            },
            _ => new KernelArguments
            {
                ["path"] = dataRoot
            }
        };
    }

    private static List<string> ExtractImagePathsFromToolOutput(string? content, string dataRoot)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return [];
        }

        var matches = System.Text.RegularExpressions.Regex.Matches(
            content,
            @"[\w\-.\\/]+?\.(png|jpg|jpeg|gif|webp|bmp)",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        var results = new List<string>();

        foreach (System.Text.RegularExpressions.Match match in matches)
        {
            if (!match.Success)
            {
                continue;
            }

            string normalizedCandidate = match.Value
                .Replace('/', Path.DirectorySeparatorChar)
                .Replace('\\', Path.DirectorySeparatorChar)
                .Trim('"')
                .TrimStart(Path.DirectorySeparatorChar);

            string fullPath = Path.IsPathRooted(normalizedCandidate)
                ? Path.GetFullPath(normalizedCandidate)
                : Path.GetFullPath(Path.Combine(dataRoot, normalizedCandidate));

            if (!fullPath.StartsWith(dataRoot, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (System.IO.File.Exists(fullPath) && IsSupportedImageExtension(fullPath) && !results.Contains(fullPath, StringComparer.OrdinalIgnoreCase))
            {
                results.Add(fullPath);
            }
        }

        return results;
    }

    private static bool PromptRefersToImage(string prompt)
    {
        string[] imageKeywords =
        [
            "zdjęcie",
            "zdjęciu",
            "obraz",
            "obrazie",
            "grafik",
            "grafice",
            "plik",
            "pliku",
            "image",
            "photo",
            "picture"
        ];

        return imageKeywords.Any(keyword => prompt.Contains(keyword, StringComparison.OrdinalIgnoreCase));
    }

    private static bool RefersToPreviouslyMentionedImage(string prompt, ChatHistory chatHistory)
    {
        string[] imageKeywords =
        [
            "zdjęcie",
            "zdjęciu",
            "obraz",
            "obrazie",
            "grafik",
            "grafice",
            "plik",
            "pliku",
            "image",
            "photo",
            "picture"
        ];

        bool promptRefersToImage = PromptRefersToImage(prompt);
        if (!promptRefersToImage)
        {
            return false;
        }

        return chatHistory.Any(message =>
            !string.IsNullOrWhiteSpace(message.Content) &&
            imageKeywords.Any(keyword => message.Content.Contains(keyword, StringComparison.OrdinalIgnoreCase)));
    }

    private static IEnumerable<string> ExtractCandidatePaths(string prompt)
    {
        var matches = System.Text.RegularExpressions.Regex.Matches(
            prompt,
            @"[\w\-.\\/]+\.(png|jpg|jpeg|gif|webp|bmp)",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        foreach (System.Text.RegularExpressions.Match match in matches)
        {
            if (match.Success)
            {
                yield return match.Value;
            }
        }
    }

    private static bool IsSupportedImageExtension(string path)
    {
        return Path.GetExtension(path).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" or ".bmp";
    }

    private static string GetImageMimeType(string imagePath)
    {
        return Path.GetExtension(imagePath).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".bmp" => "image/bmp",
            _ => "image/jpeg"
        };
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
