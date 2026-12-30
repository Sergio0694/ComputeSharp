using System;
using System.Threading;
using ComputeSharp.SourceGeneration.Extensions;
using ComputeSharp.SourceGeneration.Helpers;
using ComputeSharp.SourceGeneration.Mappings;
using ComputeSharp.SourceGeneration.Models;
using ComputeSharp.SourceGenerators.Dxc;
using ComputeSharp.SourceGenerators.Models;
using Microsoft.CodeAnalysis;
using Windows.Win32;
using Windows.Win32.Graphics.Direct3D.Dxc;
using static ComputeSharp.SourceGeneration.Diagnostics.DiagnosticDescriptors;

namespace ComputeSharp.SourceGeneration.SyntaxProcessors;

/// <inheritdoc/>
partial class HlslBytecodeSyntaxProcessor
{
    /// <inheritdoc/>
    private static partial string GetRequiresDoublePrecisionSupportAttributeName()
    {
        return "ComputeSharp.RequiresDoublePrecisionSupportAttribute";
    }

    /// <inheritdoc/>
    static partial void GetDoublePrecisionResourceDiagnostics(
        INamedTypeSymbol structDeclarationSymbol,
        bool hasRequiresDoublePrecisionSupportAttribute,
        ImmutableArrayBuilder<DiagnosticInfo> diagnostics,
        ref bool hasDoublePrecisionResources)
    {
        foreach (ISymbol memberSymbol in structDeclarationSymbol.GetMembers())
        {
            // Only instance fields are of interest
            if (memberSymbol is not IFieldSymbol { IsStatic: false, Type: INamedTypeSymbol typeSymbol } fieldSymbol)
            {
                continue;
            }

            // The field must be a buffer
            if (!HlslKnownTypes.IsStructuredBufferType(typeSymbol.GetFullyQualifiedMetadataName()))
            {
                continue;
            }

            // The buffer element type must be, or contain, a double precision value
            if (typeSymbol.TypeArguments[0] is not INamedTypeSymbol elementTypeSymbol ||
                !HlslKnownTypes.IsDoubleOrContainsDoubles(elementTypeSymbol))
            {
                continue;
            }

            // Get the field name as written by the user (which differs for captured primary constructor parameters)
            if (!ConstantBufferSyntaxProcessor.TryGetFieldAccessorName(fieldSymbol, out string? fieldName, out _))
            {
                continue;
            }

            hasDoublePrecisionResources = true;

            // The field is only reported if the shader hasn't already opted-in to double precision support
            if (!hasRequiresDoublePrecisionSupportAttribute)
            {
                diagnostics.Add(DiagnosticInfo.Create(
                    MissingRequiresDoublePrecisionSupportAttributeForBufferField,
                    fieldSymbol,
                    structDeclarationSymbol,
                    fieldName,
                    typeSymbol));
            }
        }
    }

    /// <inheritdoc/>
    private static partial ComPtr<IDxcBlob> Compile(HlslBytecodeInfoKey key, CancellationToken token)
    {
        // Try to load dxcompiler.dll and dxil.dll
        DxcLibraryLoader.LoadNativeDxcLibraries();

        token.ThrowIfCancellationRequested();

        // Compile the shader bytecode using DXC
        return DxcShaderCompiler.Instance.Compile(
            key.HlslSource.AsSpan(),
            key.CompileOptions,
            token);
    }

    /// <inheritdoc/>
    private static unsafe partial bool IsDoublePrecisionSupportRequired(IDxcBlob* d3DBlob)
    {
        return DxcShaderCompiler.Instance.IsDoublePrecisionSupportRequired(d3DBlob);
    }

    /// <inheritdoc/>
    private static partial string FixupErrorMessage(string message)
    {
        return DxcShaderCompiler.FixupExceptionMessage(message);
    }
}