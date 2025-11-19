using FirstAspireApp.AppHost.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

IDistributedApplicationBuilder builder = DistributedApplication.CreateBuilder(args);

var logger = builder.Services.BuildServiceProvider().GetRequiredService<ILogger<Program>>();

List<ExternalApplication> apps = builder.Configuration
    .GetSection(ExternalApplication.Key)
    .Get<List<ExternalApplication>>() ?? [];

if (!apps.Any())
{
    logger.LogError("No applications was registered in your appsettings.");
    return;
}

// First pass: create all resources
var resources = new Dictionary<string, IResourceBuilder<ExecutableResource>>(StringComparer.OrdinalIgnoreCase);

foreach (var app in apps)
{
    var exe = builder.AddExecutable(
            name: app.Name,
            command: "dotnet",
            workingDirectory: app.WorkingDirectory,
            args: [
                "run",
                "--project", app.Project,
                "--urls", $"http://0.0.0.0:{app.Port}"
            ])
        .WithHttpEndpoint(
            port: app.Port,
            targetPort: app.Port,
            name: "http",
            isProxied: false);

    resources[app.Name] = exe;
}

// Second pass: wire dependencies
foreach (var app in apps.Where(a => !string.IsNullOrWhiteSpace(a.DependsOn)))
{
    if (!resources.TryGetValue(app.Name, out var dependent))
    {
        logger.LogError("Unknown ExternalApplication: {Name}", app.Name);
        continue;
    }
    if (!resources.TryGetValue(app.DependsOn!, out var upstream))
    {
        logger.LogError("Unknown dependency {Dependency} for {Name}", app.DependsOn, app.Name);
        continue;
    }

    var endpoint = upstream.GetEndpoint("http");

    dependent
        .WithReference(endpoint)
        .WithEnvironment($"{app.DependsOn!.ToUpperInvariant()}_URL", endpoint)
        .WaitFor(upstream);
}

builder.Build().Run();
