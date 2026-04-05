using System.Reflection;

namespace LlmCodeEval.Tests.TestInfrastructure;

/// <summary>
/// Loads LLM-generated implementation DLLs dynamically and creates instances
/// of the requested interface implementations.
/// </summary>
public static class ImplementationLoader
{
    /// <summary>
    /// Loads the generated implementation DLL and finds a type implementing the given interface.
    /// The DLL path is provided via the IMPL_DLL_PATH environment variable.
    /// </summary>
    public static T? CreateInstance<T>() where T : class
    {
        var dllPath = Environment.GetEnvironmentVariable("IMPL_DLL_PATH");
        if (string.IsNullOrEmpty(dllPath))
            throw new InvalidOperationException(
                "IMPL_DLL_PATH environment variable is not set. " +
                "Run tests through the orchestrator or set IMPL_DLL_PATH manually.");

        if (!File.Exists(dllPath))
            throw new FileNotFoundException($"Implementation DLL not found: {dllPath}");

        var assembly = Assembly.LoadFrom(dllPath);
        var interfaceType = typeof(T);

        var implementationType = assembly.GetTypes()
            .FirstOrDefault(t => interfaceType.IsAssignableFrom(t) && t is { IsClass: true, IsAbstract: false });

        if (implementationType == null)
            throw new InvalidOperationException(
                $"No implementation of {interfaceType.Name} found in {dllPath}. " +
                $"Available types: {string.Join(", ", assembly.GetTypes().Select(t => t.FullName))}");

        return Activator.CreateInstance(implementationType) as T;
    }

    /// <summary>
    /// Checks if the environment is configured for dynamic loading.
    /// Use this in test constructors to skip tests gracefully when not running through the orchestrator.
    /// </summary>
    public static bool IsConfigured =>
        !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("IMPL_DLL_PATH"));
}
