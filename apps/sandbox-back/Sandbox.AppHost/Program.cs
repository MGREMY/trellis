// Back only: the front is a separate process, started with `pnpm exec nx serve sandbox-front`.
// Never add the front here (no AddNpmApp / AddJavaScriptApp / AddViteApp).
var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.Sandbox_Api>("api")
    .WithHttpHealthCheck("/health");

builder.Build().Run();
