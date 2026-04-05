using System.Diagnostics;
using System.Xml.Linq;
using LlmCodeEval.Orchestrator.Results;

namespace LlmCodeEval.Orchestrator.Pipeline;

/// <summary>
/// Runs xUnit tests against a generated implementation and parses TRX results.
/// </summary>
public class TestRunner
{
    private readonly string _testsProjectPath;

    public TestRunner(string testsProjectPath)
    {
        _testsProjectPath = Path.GetFullPath(testsProjectPath);
    }

    /// <summary>
    /// Runs tests for a specific scenario against the compiled DLL.
    /// Sets IMPL_DLL_PATH environment variable so the test infrastructure can load the implementation.
    /// </summary>
    public async Task<TestResult> RunTestsAsync(string scenarioId, string dllPath)
    {
        var trxFileName = $"results_{scenarioId}_{Guid.NewGuid():N}.trx";
        var resultsDir = Path.Combine(Path.GetDirectoryName(_testsProjectPath)!, "TestResults");
        Directory.CreateDirectory(resultsDir);

        var trxPath = Path.Combine(resultsDir, trxFileName);

        // Build arguments: filter by scenario trait, output TRX
        var arguments = $"test \"{_testsProjectPath}\" " +
                        $"--no-build " +
                        $"--logger \"trx;LogFileName={trxFileName}\" " +
                        $"--filter \"Scenario={scenarioId}\" " +
                        $"--results-directory \"{resultsDir}\"";

        var sw = Stopwatch.StartNew();

        using var process = new Process();
        process.StartInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = arguments,
            WorkingDirectory = Path.GetDirectoryName(_testsProjectPath)!,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        // Set the implementation DLL path as env variable for the test process
        process.StartInfo.EnvironmentVariables["IMPL_DLL_PATH"] = Path.GetFullPath(dllPath);
        process.StartInfo.EnvironmentVariables["IMPL_SCENARIO"] = scenarioId;

        process.Start();

        var stdout = await process.StandardOutput.ReadToEndAsync();
        var stderr = await process.StandardError.ReadToEndAsync();

        await process.WaitForExitAsync();
        sw.Stop();

        // Parse TRX file
        if (File.Exists(trxPath))
        {
            return ParseTrxFile(trxPath, sw.ElapsedMilliseconds);
        }

        // If TRX not found, return failure result
        return new TestResult
        {
            TotalTests = 0,
            Passed = 0,
            Failed = 0,
            Errors = 0,
            PassRate = 0,
            TestTimeMs = sw.ElapsedMilliseconds,
            Output = stdout + stderr,
            IndividualResults = []
        };
    }

    private static TestResult ParseTrxFile(string trxPath, long testTimeMs)
    {
        XNamespace ns = "http://microsoft.com/schemas/VisualStudio/TeamTest/2010";
        var doc = XDocument.Load(trxPath);

        var counters = doc.Descendants(ns + "Counters").FirstOrDefault();
        var total = int.Parse(counters?.Attribute("total")?.Value ?? "0");
        var passed = int.Parse(counters?.Attribute("passed")?.Value ?? "0");
        var failed = int.Parse(counters?.Attribute("failed")?.Value ?? "0");
        var errors = int.Parse(counters?.Attribute("error")?.Value ?? "0");

        var individualResults = doc.Descendants(ns + "UnitTestResult")
            .Select(r => new IndividualTestResult
            {
                TestName = r.Attribute("testName")?.Value ?? "Unknown",
                Outcome = r.Attribute("outcome")?.Value ?? "Unknown",
                Duration = r.Attribute("duration")?.Value ?? "00:00:00",
                ErrorMessage = r.Descendants(ns + "Message").FirstOrDefault()?.Value,
                StackTrace = r.Descendants(ns + "StackTrace").FirstOrDefault()?.Value
            })
            .ToList();

        return new TestResult
        {
            TotalTests = total,
            Passed = passed,
            Failed = failed,
            Errors = errors,
            PassRate = total > 0 ? Math.Round(100.0 * passed / total, 2) : 0,
            TestTimeMs = testTimeMs,
            IndividualResults = individualResults
        };
    }
}
