using System.Threading.Tasks;
using ComputeSharp.SourceGeneration.Helpers;
using ComputeSharp.SourceGeneration.Models;

namespace ComputeSharp.SourceGenerators.Models;

/// <summary>
/// A model representing all necessary info for a full generation pass for a shader.
/// </summary>
/// <param name="Hierarchy">The hierarchy info for the shader type.</param>
/// <param name="ThreadsX">The thread ids value for the X axis.</param>
/// <param name="ThreadsY">The thread ids value for the Y axis.</param>
/// <param name="ThreadsZ">The thread ids value for the Z axis.</param>
/// <param name="IsPixelShaderLike">Whether the compute shader is "pixel shader like", ie. outputting a pixel into a target texture.</param>
/// <param name="IsSamplerUsed">Whether or not the static sampler is used.</param>
/// <param name="ConstantBufferSizeInBytes">The size of the shader constant buffer.</param>
/// <param name="Fields">The description on shader instance fields.</param>
/// <param name="Resources">The description on shader captured resources.</param>
/// <param name="ResourceDescriptors">The sequence of resource descriptors for the shader.</param>
/// <param name="HlslInfoKey">The key with processed info on the shader.</param>
/// <param name="HlslInfoTask">The task producing the value with processed info on the shader.</param>
/// <param name="DiagnosticsTask">The task producing the discovered diagnostics, if any.</param>
internal sealed record ShaderInfo(
    HierarchyInfo Hierarchy,
    int ThreadsX,
    int ThreadsY,
    int ThreadsZ,
    bool IsPixelShaderLike,
    bool IsSamplerUsed,
    int ConstantBufferSizeInBytes,
    EquatableArray<FieldInfo> Fields,
    EquatableArray<ResourceInfo> Resources,
    EquatableArray<ResourceDescriptor> ResourceDescriptors,
    HlslBytecodeInfoKey HlslInfoKey,
    Task<HlslBytecodeInfo> HlslInfoTask,
    Task<EquatableArray<DiagnosticInfo>>? DiagnosticsTask) : IConstantBufferInfo
{
    /// <summary>
    /// Gets the value with processed info on the shader, blocking until the shader has been compiled, if needed.
    /// </summary>
    /// <returns>The value with processed info on the shader.</returns>
    public HlslBytecodeInfo GetHlslInfo()
    {
        return HlslInfoTask.GetAwaiter().GetResult();
    }

    /// <summary>
    /// Gets the discovered diagnostics, blocking until the shader has been compiled, if needed.
    /// </summary>
    /// <returns>The discovered diagnostics, if any.</returns>
    public EquatableArray<DiagnosticInfo> GetDiagnostics()
    {
        return DiagnosticsTask?.GetAwaiter().GetResult() ?? default;
    }
}