var builder = WebApplication.CreateBuilder(args);
builder.AddSharedSso();
builder.Build().RunSharedSso();
