namespace semantic_kernel_multimodal;

internal class Program
{
    static async Task Main(string[] args)
    {
        // Konfiguracja połączenia do Azure OpenAI jest trzymana w appsettings,
        // żeby można było zmieniać deployment i klucze bez ingerencji w kod
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .Build();

        // Tworzymy serwis chatu bezpośrednio, bo ten przykład nie buduje pełnego Kernela
        // i skupia się wyłącznie na jednorazowej analizie obrazów
        AzureOpenAIChatCompletionService chatCompletionService = new(
            deploymentName: configuration["AzureOpenAI:DeploymentName"]!,
            apiKey: configuration["AzureOpenAI:ApiKey"]!,
            endpoint: configuration["AzureOpenAI:Endpoint"]!,
            modelId: configuration["AzureOpenAI:ModelId"]!
        );

        // Wymuszamy odpowiedź zgodną ze schematem CameraResult,
        // żeby wynik dało się bezpiecznie zdeserializować do obiektu C#.
        var executionSettings = new OpenAIPromptExecutionSettings
        {
            ResponseFormat = typeof(CameraResult)
        };

        // Obrazy są kopiowane do katalogu output, więc szukamy ich względem AppContext.BaseDirectory.
        var imagesDirectory = Path.Combine(AppContext.BaseDirectory, "images");

        if (!Directory.Exists(imagesDirectory))
        {
            throw new DirectoryNotFoundException($"Nie znaleziono katalogu z obrazami: {imagesDirectory}");
        }

        // Program analizuje wszystkie obrazy z lokalnego katalogu images.
        var imageFiles = Directory.GetFiles(imagesDirectory, "*.jpg");
        foreach (var imageFile in imageFiles)
        {
            Console.WriteLine($"Obraz: {imageFile}");
            byte[] bytes = File.ReadAllBytes(imageFile);

            // Prompt systemowy opisuje kryteria oceny korków i awarii kamery,
            // żeby model zwracał spójne decyzje dla wszystkich obrazów.
            ChatHistory history = new ChatHistory(
                @"Jesteś AI analizującą obrazy z kamer drogowych.
Oceń poziom korków na podstawie widocznego ruchu.
Poziom Duże oznacza bardzo duże zagęszczenie ruchu, małe odległości między pojazdami i hamowanie.
Poziom Średnie oznacza dużo pojazdów, ale bez wyraźnych oznak zatrzymywania się.
Poziom Małe oznacza mały ruch i niewiele pojazdów na drodze.
Jeśli nie da się wiarygodnie określić poziomu ruchu, użyj Nieznane.
Dodatkowo oceń, czy kamera może być uszkodzona na podstawie zniekształceń, brakujących fragmentów obrazu lub innych anomalii.
Zwróć odpowiedź po polsku.
Pole Analysis ma być po polsku.
Pole TrafficCongestionLevel musi zawierać jedną z wartości: Małe, Średnie, Duże, Nieznane.
");

            // Wiadomość użytkownika jest multimodalna: zawiera jednocześnie obraz
            // oraz tekst z instrukcją, co dokładnie ma zostać ocenione.
            history.AddUserMessage([
                new ImageContent(bytes, "image/jpeg"),
                new TextContent("Przeanalizuj obraz, określ poziom korków i oceń, czy kamera może być uszkodzona.")
            ]);

            // Model zwraca odpowiedź tekstową w JSON zgodnym z CameraResult.
            var response = await chatCompletionService.GetChatMessageContentAsync(history, executionSettings);

            // Enum ma być odczytywany po nazwach tekstowych z JSON, a nie po wartościach liczbowych.
            var options = new JsonSerializerOptions
            {
                Converters = { new JsonStringEnumConverter() }
            };

            CameraResult result = JsonSerializer.Deserialize<CameraResult>(response.Content, options);

            // Kolor konsoli pozwala od razu odróżnić sprawną kamerę od potencjalnie uszkodzonej.
            Console.ForegroundColor = result.IsBroken ? ConsoleColor.Red : ConsoleColor.Green;
            Console.WriteLine($"Uszkodzona kamera: {result.IsBroken}");
            Console.WriteLine($"Poziom korków: {result.TrafficCongestionLevel}");
            Console.WriteLine($"Analiza: {result.Analysis}");
            Console.ResetColor();
            Console.WriteLine(new string('-', 40));

            // Krótka pauza ułatwia czytanie wyników, gdy przetwarzanych jest wiele obrazów pod rząd.
            await Task.Delay(1000);
        }

        // Zatrzymujemy konsolę po ostatnim obrazie, żeby można było spokojnie przeczytać wynik.
        Console.WriteLine("Analiza zakończona. Naciśnij dowolny klawisz, aby zamknąć okno.");
        Console.ReadKey(intercept: true);
    }
}