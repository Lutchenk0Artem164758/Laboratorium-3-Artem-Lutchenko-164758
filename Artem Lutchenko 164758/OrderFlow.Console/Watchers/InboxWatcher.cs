using System.Collections.Concurrent;
using OrderFlow.ConsoleApp.Models;
using OrderFlow.ConsoleApp.Persistence;
using OrderFlow.ConsoleApp.Services;

namespace OrderFlow.ConsoleApp.Watchers;

public sealed class InboxWatcher : IDisposable
{
    private readonly FileSystemWatcher _watcher;
    private readonly string _inboxPath;
    private readonly OrderPipeline _pipeline;
    private readonly OrderRepository _repository;
    private readonly SemaphoreSlim _fileSemaphore = new(2);
    private readonly ConcurrentDictionary<string, byte> _processing = new(StringComparer.OrdinalIgnoreCase);
    private bool _disposed;

    public InboxWatcher(string inboxPath, OrderPipeline pipeline, OrderRepository? repository = null)
    {
        _inboxPath = inboxPath;
        _pipeline = pipeline;
        _repository = repository ?? new OrderRepository();

        Directory.CreateDirectory(_inboxPath);
        Directory.CreateDirectory(Path.Combine(_inboxPath, "processed"));
        Directory.CreateDirectory(Path.Combine(_inboxPath, "failed"));

        _watcher = new FileSystemWatcher(_inboxPath, "*.json")
        {
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime,
            IncludeSubdirectories = false,
            EnableRaisingEvents = false
        };

        _watcher.Created += OnCreated;
    }

    public void Start()
    {
        _watcher.EnableRaisingEvents = true;
        Console.WriteLine($"Inbox watcher started: {_inboxPath}");
    }

    private async void OnCreated(object sender, FileSystemEventArgs e)
    {
        if (!_processing.TryAdd(e.FullPath, 0))
        {
            return;
        }

        await _fileSemaphore.WaitAsync();

        try
        {
            await ProcessFileAsync(e.FullPath);
        }
        finally
        {
            _processing.TryRemove(e.FullPath, out _);
            _fileSemaphore.Release();
        }
    }

    private async Task ProcessFileAsync(string path)
    {
        Console.WriteLine($"Detected file: {Path.GetFileName(path)}");

        try
        {
            await WaitUntilFileIsReadyAsync(path);
            List<Order> orders = await _repository.LoadFromJsonAsync(path);

            foreach (Order order in orders)
            {
                await _pipeline.ProcessOrderAsync(order);
            }

            MoveFile(path, Path.Combine(_inboxPath, "processed"));
            Console.WriteLine($"Imported {orders.Count} order(s) from {Path.GetFileName(path)}.");
        }
        catch (Exception ex)
        {
            string failedPath = MoveFile(path, Path.Combine(_inboxPath, "failed"));
            await File.WriteAllTextAsync(failedPath + ".error.txt", ex.ToString());
            Console.WriteLine($"Import failed for {Path.GetFileName(path)}: {ex.Message}");
        }
    }

    private static async Task WaitUntilFileIsReadyAsync(string path)
    {
        for (int attempt = 1; attempt <= 5; attempt++)
        {
            try
            {
                await using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.Read);

                if (stream.Length > 0)
                {
                    return;
                }
            }
            catch (IOException) when (attempt < 5)
            {
                await Task.Delay(200);
            }

            await Task.Delay(200);
        }
    }

    private static string MoveFile(string sourcePath, string targetDirectory)
    {
        Directory.CreateDirectory(targetDirectory);

        string targetPath = Path.Combine(targetDirectory, Path.GetFileName(sourcePath));

        if (File.Exists(targetPath))
        {
            string fileName = Path.GetFileNameWithoutExtension(sourcePath);
            string extension = Path.GetExtension(sourcePath);
            targetPath = Path.Combine(targetDirectory, $"{fileName}-{DateTime.Now:yyyyMMddHHmmssfff}{extension}");
        }

        File.Move(sourcePath, targetPath);
        return targetPath;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _watcher.EnableRaisingEvents = false;
        _watcher.Created -= OnCreated;
        _watcher.Dispose();
        _fileSemaphore.Dispose();
        _disposed = true;
    }
}
