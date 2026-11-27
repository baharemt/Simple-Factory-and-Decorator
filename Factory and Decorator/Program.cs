using System;
using System.Collections.Generic;

// ==========================================
// Program
// ==========================================

var config = "InMemory";

try
{
    var factory = new ReportRepositoryFactory();

    // 1. Create the concrete repository
    IReportRepository repository = factory.Build(config);

    // 2. Repository without decorators
    repository.Save(new Report(1, "Simple Report", "Content"));
    repository.GetById(1);

    // 3. Repository with Logging Decorator
    IReportRepository loggingRepo =
        new LoggingReportRepository(repository);

    loggingRepo.Save(new Report(2, "Log Report", "Content"));
    loggingRepo.GetById(2);

    // 4. Repository with Metrics and Logging Decorators
    var metrics = new MetricsReportRepository(repository);

    IReportRepository decoratedRepo =
        new LoggingReportRepository(metrics);

    for (int i = 3; i <= 10; i++)
    {
        decoratedRepo.Save(
            new Report(i, $"Report {i}", $"Content {i}"));
    }

    for (int i = 1; i <= 10; i++)
    {
        decoratedRepo.GetById(i);
    }

    // Not found scenario
    decoratedRepo.GetById(999);

    // Print metrics
    Console.WriteLine("\n--- Metrics ---");

    Console.WriteLine($"Successful Saves: {metrics.SuccessfulSaves}");
    Console.WriteLine($"Failed Saves: {metrics.FailedSaves}");

    Console.WriteLine($"Get Hits: {metrics.GetHits}");
    Console.WriteLine($"Get Misses: {metrics.GetMisses}");
    Console.WriteLine($"Failed Gets: {metrics.FailedGets}");
}
catch (Exception ex)
{
    Console.WriteLine($"Error: {ex.Message}");
}


// ==========================================
// Model
// ==========================================

public record Report(int Id, string Title, string Content);


// ==========================================
// Component Interface
// ==========================================

public interface IReportRepository
{
    void Save(Report report);

    Report? GetById(int id);
}


// ==========================================
// Simple Factory
// ==========================================

public class ReportRepositoryFactory
{
    public IReportRepository Build(string type)
    {
        if (string.IsNullOrWhiteSpace(type))
        {
            throw new ArgumentException(
                "Repository type is required.", nameof(type));
        }

        return type.Trim().ToLowerInvariant() switch
        {
            "inmemory" => new InMemoryReportRepository(),

            "file" => new FileReportRepository(),

            _ => throw new NotSupportedException(
                $"Repository type '{type}' is not supported.")
        };
    }
}


// ==========================================
// Concrete Component 1
// ==========================================

public class InMemoryReportRepository : IReportRepository
{
    private readonly Dictionary<int, Report> _storage = new();

    public Report? GetById(int id)
    {
        return _storage.TryGetValue(id, out var report)
            ? report
            : null;
    }

    public void Save(Report report)
    {
        ArgumentNullException.ThrowIfNull(report);

        _storage[report.Id] = report;
    }
}


// ==========================================
// Concrete Component 2
// ==========================================

// Educational stub.
// Actual file persistence is intentionally omitted.

public class FileReportRepository : IReportRepository
{
    private readonly Dictionary<int, Report> _storage = new();

    public Report? GetById(int id)
    {
        return _storage.TryGetValue(id, out var report)
            ? report
            : null;
    }

    public void Save(Report report)
    {
        ArgumentNullException.ThrowIfNull(report);

        _storage[report.Id] = report;
    }
}


// ==========================================
// Decorator 1: Logging
// ==========================================

public class LoggingReportRepository : IReportRepository
{
    private readonly IReportRepository _inner;

    public LoggingReportRepository(IReportRepository inner)
    {
        _inner = inner
            ?? throw new ArgumentNullException(nameof(inner));
    }

    public Report? GetById(int id)
    {
        Console.WriteLine($"Fetching report {id}...");

        try
        {
            var report = _inner.GetById(id);

            Console.WriteLine(
                report is null
                    ? "Report not found."
                    : "Report found.");

            return report;
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"Fetch failed: {ex.GetType().Name}");

            throw;
        }
        finally
        {
            Console.WriteLine("Fetch operation ended.");
        }
    }

    public void Save(Report report)
    {
        Console.WriteLine("Starting save...");

        try
        {
            _inner.Save(report);

            Console.WriteLine("Report saved successfully.");
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"Save failed: {ex.GetType().Name}");

            throw;
        }
        finally
        {
            Console.WriteLine("Save operation ended.");
        }
    }
}


// ==========================================
// Decorator 2: Metrics
// ==========================================

public class MetricsReportRepository : IReportRepository
{
    private readonly IReportRepository _inner;

    public int GetHits { get; private set; }

    public int GetMisses { get; private set; }

    public int FailedGets { get; private set; }

    public int SuccessfulSaves { get; private set; }

    public int FailedSaves { get; private set; }

    public MetricsReportRepository(IReportRepository inner)
    {
        _inner = inner
            ?? throw new ArgumentNullException(nameof(inner));
    }

    public Report? GetById(int id)
    {
        try
        {
            var report = _inner.GetById(id);

            if (report is null)
                GetMisses++;
            else
                GetHits++;

            return report;
        }
        catch
        {
            FailedGets++;

            throw;
        }
    }

    public void Save(Report report)
    {
        try
        {
            _inner.Save(report);

            SuccessfulSaves++;
        }
        catch
        {
            FailedSaves++;

            throw;
        }
    }
}