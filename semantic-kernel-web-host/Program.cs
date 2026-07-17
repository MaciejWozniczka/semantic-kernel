var builder = DistributedApplication.CreateBuilder(args);

// Add the Customer API first so the chat app can depend on it.
var customerApi = builder.AddProject<Projects.semantic_kernel_web_customer_api>("customerapi");

// Start the chat application only after the API is ready.
builder.AddProject<Projects.semantic_kernel_web_chat>("chat")
    .WaitFor(customerApi);

builder.Build().Run();
