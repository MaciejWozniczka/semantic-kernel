namespace semantic_kernel_chat;

internal class Program
{
    static async Task Main(string[] args)
    {
        // Konfiguracja jest trzymana w appsettings, żeby można było przełączać providerów
        // i klucze bez modyfikowania kodu aplikacji
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .Build();

        // Jeden przełącznik określa, z którego backendu LLM korzysta aplikacja
        var provider = configuration["AI:Provider"] ?? "AzureOpenAI";

        var builder = Kernel.CreateBuilder();

        // Rejestrujemy providera i od razu dobieramy jego ustawienia wykonania
        var settings = provider switch
        {
            "AzureAIInference" => RegisterAzureAIInference(builder, configuration),
            "AzureOpenAI" => RegisterAzureOpenAI(builder, configuration)
        };

        var kernel = builder.Build();

        // Uruchamiamy chat
        await RunChatAsync(kernel, settings, provider);
    }

    private static async Task RunChatAsync(Kernel kernel, PromptExecutionSettings settings, string provider)
    {
        var chatCompletionService = kernel.GetRequiredService<IChatCompletionService>();
        var history = new ChatHistory(
            "Jesteś opiekunem dzieci, który pomaga odpowiadać na złożone pytania najmłodszych oraz opowiada bajki. " +
            "Zawsze odpowiadaj z zafascynowaniem, tak by zainteresować najmłodszych słuchaczy.");

        // Reducer ogranicza długość historii i utrzymuje kontekst przez streszczenie starszych wiadomości
        var reducer = new ChatHistorySummarizationReducer(chatCompletionService, 2, 2);

        Console.WriteLine("Cześć, jak mogę pomóc?\n");

        while (true)
        {
            var prompt = Console.ReadLine();

            if (string.IsNullOrEmpty(prompt))
            {
                break;
            }

            history.AddUserMessage(prompt);

            // Składamy pełną odpowiedź z kawałków streamingu, żeby móc ją potem dodać do historii
            var fullMessage = "";
            ChatTokenUsage? usage = null;

            await foreach (var chunk in chatCompletionService.GetStreamingChatMessageContentsAsync(history, settings))
            {
                Console.Write(chunk.Content);
                fullMessage += chunk.Content;

                // Usage odczytujemy tylko tam, gdzie znamy stabilny typ zwracany przez SDK
                if (provider == "AzureOpenAI" && chunk.InnerContent is StreamingChatCompletionUpdate update)
                {
                    usage = update.Usage;
                }
            }

            if (usage is not null)
            {
                Console.WriteLine($"\n\nInput tokens: {usage.InputTokenCount}. Output tokens: {usage.OutputTokenCount}. Total tokens: {usage.TotalTokenCount}\n");
            }
            else
            {
                Console.WriteLine();
                Console.WriteLine();
            }

            // Do historii zapisujemy gotową odpowiedź asystenta, nie pojedyncze chunki streamingu
            history.AddAssistantMessage(fullMessage);

            // Streszczamy dotychczasowe wiadomości, żeby zredukować koszty tokenów
            var reducedMessages = await reducer.ReduceAsync(history);

            if (reducedMessages is not null)
            {
                history = new ChatHistory(reducedMessages);
            }
        }
    }

    private static PromptExecutionSettings RegisterAzureAIInference(IKernelBuilder builder, IConfiguration configuration)
    {
        // Azure AI Inference pracuje na modelId i inference endpoint
        var modelId = configuration["AzureAIInference:ModelId"];
        var endpoint = configuration["AzureAIInference:Endpoint"];
        var apiKey = configuration["AzureAIInference:ApiKey"];

        builder.AddAzureAIInferenceChatCompletion(modelId, apiKey, new Uri(endpoint));

        return new AzureAIInferencePromptExecutionSettings
        {
            Temperature = 0.9f,
            MaxTokens = 5000
        };
    }

    private static PromptExecutionSettings RegisterAzureOpenAI(IKernelBuilder builder, IConfiguration configuration)
    {
        // Azure OpenAI wymaga nazwy deploymentu, a nie tylko nazwy modelu
        var deploymentName = configuration["AzureOpenAI:DeploymentName"];
        var endpoint = configuration["AzureOpenAI:Endpoint"];
        var apiKey = configuration["AzureOpenAI:ApiKey"];

        builder.AddAzureOpenAIChatCompletion(deploymentName, endpoint, apiKey);

        return new AzureOpenAIPromptExecutionSettings
        {
            Temperature = 0.9f,
            MaxTokens = 5000
        };
    }
}
