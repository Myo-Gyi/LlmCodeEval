using System.Diagnostics;
using LlmCodeEval.Orchestrator.Results;

namespace LlmCodeEval.Orchestrator.Pipeline;

/// <summary>
/// Dynamically creates a .csproj, writes generated code, and builds it.
/// </summary>
public class ProjectBuilder
{
    private readonly string _contractsProjectPath;

    public ProjectBuilder(string contractsProjectPath)
    {
        _contractsProjectPath = Path.GetFullPath(contractsProjectPath);
    }

    /// <summary>
    /// Builds the generated code into a DLL. Returns the compilation result with the output DLL path.
    /// </summary>
    public async Task<CompilationResult> BuildAsync(string generatedCodePath, string workingDirectory)
    {
        var projectDir = Path.Combine(workingDirectory, "build");
        Directory.CreateDirectory(projectDir);

        // Copy the generated .cs file
        var sourceFile = Path.Combine(projectDir, "Implementation.cs");
        File.Copy(generatedCodePath, sourceFile, overwrite: true);

        // Generate .csproj
        var csprojPath = Path.Combine(projectDir, "GeneratedImpl.csproj");
        var csprojContent = GenerateCsproj();
        await File.WriteAllTextAsync(csprojPath, csprojContent);

        // Run dotnet build
        var sw = Stopwatch.StartNew();
        var (exitCode, stdout, stderr) = await RunProcessAsync("dotnet", $"build \"{csprojPath}\" --no-incremental -c Release", projectDir);
        sw.Stop();

        var dllPath = Path.Combine(projectDir, "bin", "Release", "net8.0", "GeneratedImpl.dll");

        return new CompilationResult
        {
            Success = exitCode == 0 && File.Exists(dllPath),
            DllPath = File.Exists(dllPath) ? dllPath : null,
            Errors = stderr,
            Output = stdout,
            BuildTimeMs = sw.ElapsedMilliseconds
        };
    }

    private string GenerateCsproj()
    {
        return $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
                <Nullable>enable</Nullable>
                <ImplicitUsings>enable</ImplicitUsings>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="{_contractsProjectPath}" />
              </ItemGroup>
            </Project>
            """;
    }

    public static async Task<(int ExitCode, string Stdout, string Stderr)> RunProcessAsync(
        string fileName,
        string arguments,
        string workingDirectory)
    {
        using var process = new Process();
        process.StartInfo = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        process.Start();

        var stdout = await process.StandardOutput.ReadToEndAsync();
        var stderr = await process.StandardError.ReadToEndAsync();

        await process.WaitForExitAsync();

        return (process.ExitCode, stdout, stderr);
    }
}
