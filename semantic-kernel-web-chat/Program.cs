using Azure;
using Azure.Search.Documents.Indexes;
using System.Diagnostics.CodeAnalysis;

namespace Chat;

/// <summary>
/// Punkt wejścia aplikacji webowej czatu opartego o Semantic Kernel.
/// </summary>
public class Program
{
    /// <summary>
    /// Konfiguruje usługi, wtyczki i potok HTTP aplikacji.
    /// </summary>
    /// <param name="args">Argumenty przekazane przy uruchomieniu aplikacji.</param>
    [Experimental("SKEXP0010")]
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.AddServiceDefaults();

        // Dodaje binder modelu dla typu AuthorRole używanego przez Semantic Kernel.
        builder.Services.AddControllersWithViews(options => {
            options.ModelBinderProviders.Insert(0, new AuthorRoleBinderProvider());
        }).AddRazorRuntimeCompilation();

        // Rejestruje Semantic Kernel i lokalne wtyczki.
        var kernelBuilder = builder.Services.AddKernel();

        // Rejestruje usługę Azure OpenAI odpowiedzialną za odpowiedzi czatu.
        builder.Services.AddAzureOpenAIChatCompletion(
            deploymentName: builder.Configuration.GetValue<string>("AzureOpenAI:DeploymentName")!,
            endpoint: builder.Configuration.GetValue<string>("AzureOpenAI:Endpoint")!,
            apiKey: builder.Configuration.GetValue<string>("AzureOpenAI:ApiKey")!);

        // Rejestruje RAG z Azure AI Search.
        builder.Services.AddAzureOpenAIEmbeddingGenerator(
            deploymentName: builder.Configuration.GetValue<string>("AzureAISearch:DeploymentName")!,
            endpoint: builder.Configuration.GetValue<string>("AzureOpenAI:Endpoint")!,
            apiKey: builder.Configuration.GetValue<string>("AzureOpenAI:ApiKey")!);

        builder.Services.AddSingleton(_ => new SearchIndexClient(
            endpoint: new Uri(builder.Configuration.GetValue<string>("AzureAISearch:Endpoint")!),
            credential: new AzureKeyCredential(builder.Configuration.GetValue<string>("AzureAISearch:ApiKey")!)));

        builder.Services.AddAzureAISearchVectorStore();
        builder.Services.AddTransient<SmartHomeProHubSearch>();

        // Dodawanie pluginów
        kernelBuilder.Plugins.AddFromType<GetDateTime>();
        kernelBuilder.Plugins.AddFromType<GetNbpCurrencyRate>();
        kernelBuilder.Plugins.AddFromType<SmartHomeProHubSearch>();

        // Dodawanie serwerów MCP
        await AddFIleSystemMcpServer(kernelBuilder);
        await AddGithubMcpServer(kernelBuilder, builder.Configuration.GetValue<string>("Github:Token"));
        await AddSerpApiMcpServer(
            kernelBuilder,
            builder.Configuration.GetValue<string>("SerpApi:ApiKey"),
            builder.Configuration.GetValue<string>("SerpApi:Endpoint"));

        // Dodawanie api
        var customerPlugin = await OpenApiKernelPluginFactory.CreateFromOpenApiAsync(
            pluginName: "customers",
            uri: new Uri("https://localhost:7049/swagger/v1/swagger.json"));

        kernelBuilder.Plugins.Add(customerPlugin);

        // Pozwala modelowi wywoływać wiele funkcji równolegle.
        FunctionChoiceBehaviorOptions options = new() { AllowConcurrentInvocation = true };

        builder.Services.AddTransient<PromptExecutionSettings>(_ => new OpenAIPromptExecutionSettings {
            Temperature = 0.75,
            FunctionChoiceBehavior = FunctionChoiceBehavior.Auto(options: options)
        });

        var app = builder.Build();

        app.MapDefaultEndpoints();

        // Konfiguruje potok obsługi żądań HTTP.
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/Error");
            // Domyślna wartość HSTS wynosi 30 dni i może zostać zmieniona dla produkcji.
            app.UseHsts();
        }

        app.UseHttpsRedirection();
        app.UseStaticFiles();

        app.UseRouting();

        app.UseAuthorization();

        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}");

        app.Run();
    }

    private static async Task AddFIleSystemMcpServer(IKernelBuilder kernelBuilder)
    {
        var mcpClient = await McpClient.CreateAsync(new StdioClientTransport(new StdioClientTransportOptions()
        {
            Name = "FileSystem",
            Command = "npx",
            Arguments = ["-y", "@modelcontextprotocol/server-filesystem", "C:\\Users\\maciej.wozniczka\\source\\private\\semantic-kernel\\semantic-kernel-web-chat\\Data\\"]
        }));

        var tools = await mcpClient.ListToolsAsync();

        kernelBuilder.Plugins.AddFromFunctions("FileSystem", tools.Select(s => s.AsKernelFunction()));
    }

    private static async Task AddGithubMcpServer(IKernelBuilder kernelBuilder, string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return;
        }

        var mcpClient = await McpClient.CreateAsync(new HttpClientTransport(new()
        {
            Name = "Github",
            Endpoint = new Uri("https://api.githubcopilot.com/mcp/"),
            AdditionalHeaders = new Dictionary<string, string>
            {
                ["Authorization"] = $"Bearer {token}"
            }
        }));

        var tools = await mcpClient.ListToolsAsync();

        kernelBuilder.Plugins.AddFromFunctions("Github", tools.Select(s => s.AsKernelFunction()));
    }

    private static async Task AddSerpApiMcpServer(IKernelBuilder kernelBuilder, string? apiKey, string? endpoint)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return;
        }

        var mcpClient = await McpClient.CreateAsync(new HttpClientTransport(new()
        {
            Name = "SerpApi",
            Endpoint = new Uri(string.IsNullOrWhiteSpace(endpoint)
                ? "https://mcp.serpapi.com/mcp"
                : endpoint),
            AdditionalHeaders = new Dictionary<string, string>
            {
                ["Authorization"] = $"Bearer {apiKey}"
            }
        }));

        var tools = await mcpClient.ListToolsAsync();

        kernelBuilder.Plugins.AddFromFunctions("SerpApi", tools.Select(s => s.AsKernelFunction()));
    }
}
