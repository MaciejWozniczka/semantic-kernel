namespace Chat;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.AddServiceDefaults();

        //Add Model Binder for SK AuthorRole
        builder.Services.AddControllersWithViews(options => {
            options.ModelBinderProviders.Insert(0, new AuthorRoleBinderProvider());
        }).AddRazorRuntimeCompilation();

        //Add Semantic Kernel
        var kernelBuilder = builder.Services.AddKernel();

        kernelBuilder.Plugins.AddFromType<GetDateTime>();
        kernelBuilder.Plugins.AddFromType<GetNbpCurrencyRate>();

        var customerPlugin = await OpenApiKernelPluginFactory.CreateFromOpenApiAsync(
            pluginName: "customers",
            uri: new Uri("https://localhost:7049/swagger/v1/swagger.json"));

        kernelBuilder.Plugins.Add(customerPlugin);

        //Add Azure OpenAI Service
        builder.Services.AddAzureOpenAIChatCompletion(
            deploymentName: builder.Configuration.GetValue<string>("AzureOpenAI:DeploymentName")!,
            endpoint: builder.Configuration.GetValue<string>("AzureOpenAI:Endpoint")!,
            apiKey: builder.Configuration.GetValue<string>("AzureOpenAI:ApiKey")!);

        // Enable concurrent invocation of functions to get the latest news and the current time.
        FunctionChoiceBehaviorOptions options = new() { AllowConcurrentInvocation = true };

        builder.Services.AddTransient<PromptExecutionSettings>( _ => new OpenAIPromptExecutionSettings {
            Temperature = 0.75,
            FunctionChoiceBehavior = FunctionChoiceBehavior.Auto(options: options)
        });

        var app = builder.Build();

        app.MapDefaultEndpoints();

        // Configure the HTTP request pipeline.
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/Error");
            // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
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
}
