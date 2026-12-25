using IntelliSched.Domain.Enums;
using IntelliSched.Domain.Exceptions;
using IntelliSched.Domain.Interfaces;
using IntelliSched.Infrastructure.EngineClient;
using Microsoft.Extensions.Options;
using Xunit;

namespace IntelliSched.IntegrationTests;

public sealed class EngineProcessBoundaryTests
{
    [Fact]
    public async Task CppEngineClient_MissingExecutable_ThrowsStructuredDomainException()
    {
        var client = new CppSchedulingEngineClient(Options.Create(new SchedulingEngineOptions
        {
            ExecutablePath = "/nonexistent/path/intellisched_engine",
            TimeoutMs = 2000
        }));

        var req = new EngineScheduleRequest(SchedulingAlgorithm.Fcfs, 4, Array.Empty<EngineJobInput>(), Array.Empty<EngineResourceInput>());
        var ex = await Assert.ThrowsAsync<DomainValidationException>(() => client.ExecuteAsync(req));
        Assert.Equal("ENGINE_NOT_FOUND", ex.Code);
    }
}
