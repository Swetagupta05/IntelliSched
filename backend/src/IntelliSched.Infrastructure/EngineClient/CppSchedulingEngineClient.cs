using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using IntelliSched.Domain.Enums;
using IntelliSched.Domain.Exceptions;
using IntelliSched.Domain.Interfaces;
using Microsoft.Extensions.Options;

namespace IntelliSched.Infrastructure.EngineClient;

public sealed class SchedulingEngineOptions
{
    public const string SectionName = "SchedulingEngine";
    public string ExecutablePath { get; set; } = string.Empty;
    public int TimeoutMs { get; set; } = 10000;
    public int MaxOutputBytes { get; set; } = 5 * 1024 * 1024;
}

public sealed class CppSchedulingEngineClient : ISchedulingEngineClient
{
    private readonly SchedulingEngineOptions _options;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public CppSchedulingEngineClient(IOptions<SchedulingEngineOptions> options)
    {
        _options = options.Value;
    }

    public async Task<EngineScheduleResponse> ExecuteAsync(EngineScheduleRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.ExecutablePath) || !File.Exists(_options.ExecutablePath))
        {
            throw new DomainValidationException(
                "ENGINE_NOT_FOUND",
                $"C++ scheduling engine executable was not found at '{_options.ExecutablePath}'.");
        }

        var payload = new
        {
            contractVersion = "1.0",
            algorithm = request.Algorithm switch
            {
                SchedulingAlgorithm.Fcfs => "FCFS",
                SchedulingAlgorithm.Sjf => "SJF",
                SchedulingAlgorithm.Priority => "PRIORITY",
                SchedulingAlgorithm.RoundRobin => "ROUND_ROBIN",
                SchedulingAlgorithm.Edf => "EDF",
                _ => "FCFS"
            },
            timeQuantum = request.TimeQuantum,
            jobs = request.Jobs,
            resources = request.Resources
        };

        var inputJson = JsonSerializer.Serialize(payload, JsonOptions);

        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = _options.ExecutablePath,
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardInputEncoding = Encoding.UTF8,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            }
        };

        var sw = Stopwatch.StartNew();
        process.Start();

        await process.StandardInput.WriteAsync(inputJson.AsMemory(), cancellationToken);
        await process.StandardInput.FlushAsync(cancellationToken);
        process.StandardInput.Close();

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(_options.TimeoutMs);

        var stdoutTask = ReadBoundedAsync(process.StandardOutput, _options.MaxOutputBytes, timeoutCts.Token);
        var stderrTask = process.StandardError.ReadToEndAsync(timeoutCts.Token);

        try
        {
            await process.WaitForExitAsync(timeoutCts.Token);
        }
        catch (OperationCanceledException)
        {
            try { process.Kill(entireProcessTree: true); } catch { /* best-effort cleanup */ }
            throw new DomainValidationException("ENGINE_TIMEOUT", $"Scheduling engine exceeded timeout of {_options.TimeoutMs}ms.");
        }

        sw.Stop();
        var stdout = await stdoutTask;
        var stderr = await stderrTask;

        if (string.IsNullOrWhiteSpace(stdout))
        {
            throw new DomainValidationException("ENGINE_EMPTY_OUTPUT", $"Scheduling engine exited with code {process.ExitCode}. Stderr: {stderr}");
        }

        using var doc = JsonDocument.Parse(stdout);
        var root = doc.RootElement;
        var status = root.TryGetProperty("status", out var statusProp) ? statusProp.GetString() : null;

        if (process.ExitCode != 0 || !string.Equals(status, "success", StringComparison.OrdinalIgnoreCase))
        {
            var errCode = "ENGINE_ERROR";
            var errMsg = $"Engine failed with exit code {process.ExitCode}";
            if (root.TryGetProperty("error", out var errObj))
            {
                errCode = errObj.TryGetProperty("code", out var c) ? c.GetString() ?? errCode : errCode;
                errMsg = errObj.TryGetProperty("message", out var m) ? m.GetString() ?? errMsg : errMsg;
            }
            throw new DomainValidationException(errCode, errMsg);
        }

        var parsed = JsonSerializer.Deserialize<EngineWireResponse>(stdout, JsonOptions)
            ?? throw new DomainValidationException("ENGINE_MALFORMED_JSON", "Failed to deserialize scheduling engine response.");

        return new EngineScheduleResponse(
            parsed.ContractVersion,
            parsed.Status,
            parsed.Algorithm,
            parsed.Schedule,
            parsed.Metrics,
            parsed.Warnings ?? Array.Empty<string>(),
            sw.ElapsedMilliseconds);
    }

    private static async Task<string> ReadBoundedAsync(StreamReader reader, int maxBytes, CancellationToken ct)
    {
        var sb = new StringBuilder();
        var buffer = new char[4096];
        int totalChars = 0;
        int read;
        while ((read = await reader.ReadAsync(buffer.AsMemory(0, buffer.Length), ct)) > 0)
        {
            totalChars += read;
            if (totalChars > maxBytes)
                throw new DomainValidationException("ENGINE_OUTPUT_LIMIT", "Scheduling engine output exceeded maximum allowed size.");
            sb.Append(buffer, 0, read);
        }
        return sb.ToString();
    }

    private sealed record EngineWireResponse(
        string ContractVersion,
        string Status,
        string Algorithm,
        [property: JsonRequired] IReadOnlyList<EngineScheduleItemOutput> Schedule,
        [property: JsonRequired] EngineMetricsOutput Metrics,
        IReadOnlyList<string>? Warnings);
}
