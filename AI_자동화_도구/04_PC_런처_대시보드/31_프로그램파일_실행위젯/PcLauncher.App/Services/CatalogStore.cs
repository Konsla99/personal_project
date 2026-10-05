using System.Text.Json;
using PcLauncher.App.Models;

namespace PcLauncher.App.Services;

public sealed class CatalogStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _catalogPath;

    public CatalogStore()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PcLauncher",
            "catalog.json"))
    {
    }

    public CatalogStore(string catalogPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(catalogPath);
        _catalogPath = Path.GetFullPath(catalogPath);
    }

    public string CatalogPath => _catalogPath;
    public string? RecoveryNotice { get; private set; }

    public async Task<LauncherCatalog> LoadAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (!File.Exists(_catalogPath))
            {
                return LauncherCatalog.CreateDefault();
            }

            try
            {
                await using var stream = new FileStream(
                    _catalogPath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    bufferSize: 16 * 1024,
                    useAsync: true);

                var catalog = await JsonSerializer.DeserializeAsync<LauncherCatalog>(
                    stream,
                    JsonOptions,
                    cancellationToken);

                if (catalog is null || catalog.Groups is null || catalog.Items is null)
                {
                    return await BackUpInvalidCatalogAsync(cancellationToken);
                }

                if (catalog.Groups.Count == 0)
                {
                    var defaultGroup = LauncherCatalog.CreateDefault().Groups[0];
                    catalog = catalog with { Groups = [defaultGroup] };
                }

                return catalog;
            }
            catch (JsonException)
            {
                return await BackUpInvalidCatalogAsync(cancellationToken);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SaveAsync(LauncherCatalog catalog, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        await _gate.WaitAsync(cancellationToken);
        string? temporaryPath = null;

        try
        {
            var directory = Path.GetDirectoryName(_catalogPath)!;
            Directory.CreateDirectory(directory);
            temporaryPath = Path.Combine(directory, $"catalog.{Guid.NewGuid():N}.tmp");

            await using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 16 * 1024,
                useAsync: true))
            {
                await JsonSerializer.SerializeAsync(stream, catalog, JsonOptions, cancellationToken);
                await stream.FlushAsync(cancellationToken);
            }

            File.Move(temporaryPath, _catalogPath, overwrite: true);
        }
        finally
        {
            try
            {
                if (temporaryPath is not null && File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
            finally
            {
                _gate.Release();
            }
        }
    }

    private async Task<LauncherCatalog> BackUpInvalidCatalogAsync(CancellationToken cancellationToken)
    {
        var backupPath = _catalogPath + $".corrupt-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}";
        await using (var source = new FileStream(_catalogPath, FileMode.Open, FileAccess.Read, FileShare.Read, 16 * 1024, true))
        await using (var destination = new FileStream(backupPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 16 * 1024, true))
        {
            await source.CopyToAsync(destination, cancellationToken);
        }

        RecoveryNotice = $"카탈로그 형식이 올바르지 않아 원본을 백업했습니다: {backupPath}";
        return LauncherCatalog.CreateDefault();
    }
}
