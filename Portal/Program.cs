var builder = WebApplication.CreateBuilder(args);
if (!builder.Environment.IsDevelopment() ||
    builder.Configuration["DemoPassword"] is not { Length: >= 16 })
    throw new InvalidOperationException("Demo requires Development and a 16+ character DemoPassword.");

builder.AddSharedSso();
builder.Build().RunSharedSso();
