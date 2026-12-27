using Microsoft.CodeAnalysis;

namespace ComputeSharp.SourceGeneration.Models;

/// <summary>
/// A model with the info needed to create diagnostics for a compiled shader, without keeping symbols alive.
/// </summary>
/// <param name="TypeName">The name of the shader type.</param>
/// <param name="TypeLocation">The location of the shader type, if available.</param>
/// <param name="RequiresDoublePrecisionSupportAttributeLocation">The location of the attribute requiring double precision support, if present.</param>
internal readonly record struct HlslBytecodeDiagnosticsInfo(
    string TypeName,
    Location? TypeLocation,
    Location? RequiresDoublePrecisionSupportAttributeLocation);
