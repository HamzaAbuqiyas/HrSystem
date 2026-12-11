using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Seeding;

// Starting data lives in JSON FILES (repo folder "seed/"), never in C#:
//   seed/reference/*.json  -> lists and settings every install needs (leave types, categories, tax rates...)
//   seed/demo/*.json       -> a demo company, loaded only when "Seed:Demo" is true
// A seeder fills a table only when it is EMPTY, so real data is never overwritten.
public sealed class SeedFiles(IConfiguration configuration, IHostEnvironment environment, ILogger<SeedFiles> logger)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public bool DemoEnabled => configuration.GetValue<bool>("Seed:Demo");

    public Task<List<T>> ReferenceAsync<T>(string file, CancellationToken ct = default) => ReadAsync<T>(Path.Combine("reference", file), ct);

    public async Task<T?> ReferenceObjectAsync<T>(string file, CancellationToken ct = default) where T : class
    {
        var path = Resolve(Path.Combine("reference", file));
        if (path is null) return null;
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<T>(stream, Json, ct);
    }

    public Task<List<T>> DemoAsync<T>(string file, CancellationToken ct = default) =>
        DemoEnabled ? ReadAsync<T>(Path.Combine("demo", file), ct) : Task.FromResult(new List<T>());

    private async Task<List<T>> ReadAsync<T>(string relativePath, CancellationToken ct)
    {
        var path = Resolve(relativePath);
        if (path is null) return [];
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<List<T>>(stream, Json, ct) ?? [];
    }

    private string? Resolve(string relativePath)
    {
        var root = configuration["Seed:Path"] ?? FindSeedFolder(environment.ContentRootPath);
        var path = root is null ? null : Path.Combine(root, relativePath);
        if (path is not null && File.Exists(path)) return path;
        logger.LogWarning("Seed file {File} not found: nothing loaded", relativePath);
        return null;
    }

    // Docker: /app/seed (mounted). Local runs: walk up from the project folder to the repo's "seed" folder.
    private static string? FindSeedFolder(string start)
    {
        for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "seed");
            if (Directory.Exists(Path.Combine(candidate, "reference"))) return candidate;
        }
        return null;
    }
}

public static class SeedingExtensions
{
    public static IServiceCollection AddSeedFiles(this IServiceCollection services) => services.AddSingleton<SeedFiles>();

}
