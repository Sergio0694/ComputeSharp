using Microsoft.CodeAnalysis;

namespace ComputeSharp.SourceGeneration.Extensions;

/// <summary>
/// Extension methods for the <see cref="ParseOptions"/> type.
/// </summary>
internal static class ParseOptionsExtensions
{
    /// <summary>
    /// Gets the value of a boolean compiler feature.
    /// </summary>
    /// <param name="options">The input <see cref="ParseOptions"/> instance.</param>
    /// <param name="featureName">The name of the feature to look up.</param>
    /// <param name="defaultValue">The value to return if the feature is not set, or if its value is not valid.</param>
    /// <returns>The value of the requested feature, or <paramref name="defaultValue"/>.</returns>
    public static bool GetBooleanFeatureValue(this ParseOptions options, string featureName, bool defaultValue = false)
    {
        if (options.Features.TryGetValue(featureName, out string? value) && bool.TryParse(value, out bool result))
        {
            return result;
        }

        return defaultValue;
    }
}
