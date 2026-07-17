var builder = DistributedApplication.CreateBuilder(args);

// Najpierw uruchamiamy API klientów, aby aplikacja czatu mogła z niego korzystać.
var customerApi = builder.AddProject<Projects.semantic_kernel_web_customer_api>("customerapi");

// Aplikację czatu uruchamiamy dopiero po gotowości API.
builder.AddProject<Projects.semantic_kernel_web_chat>("chat")
    .WaitFor(customerApi);

builder.Build().Run();
