using System;
using System.Linq;
using ComputeSharp.D2D1.SourceGenerators;
using ComputeSharp.Tests.SourceGenerators.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ComputeSharp.D2D1.Tests.SourceGenerators;

[TestClass]
public class Test_D2DPixelShaderDescriptorGenerator_Incrementality
{
    [TestMethod]
    public void ModifiedStatement_ModifiesOutput()
    {
        const string source = """
            using ComputeSharp;
            using ComputeSharp.D2D1;
            using float4 = global::ComputeSharp.Float4;

            [D2DInputCount(0)]
            [D2DGeneratedPixelShaderDescriptor]
            internal readonly partial struct MyShader : ID2D1PixelShader
            {
                public float4 Execute()
                {
                    return 0;
                }
            }
            """;

        const string updatedSource = """
            using ComputeSharp;
            using ComputeSharp.D2D1;
            using float4 = global::ComputeSharp.Float4;

            [D2DInputCount(0)]
            [D2DGeneratedPixelShaderDescriptor]
            internal readonly partial struct MyShader : ID2D1PixelShader
            {
                public float4 Execute()
                {
                    // Some dummy comment
                    return 42;
                }
            }
            """;

        CSharpGeneratorTest<D2DPixelShaderDescriptorGenerator>.VerifyIncrementalSteps(
            source,
            updatedSource,
            executeReason: IncrementalStepRunReason.Modified,
            diagnosticsReason: null,
            outputReason: IncrementalStepRunReason.Modified,
            diagnosticsSourceReason: null,
            sourceReason: IncrementalStepRunReason.Modified);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(20)]
    [DataRow(50)]
    [DataRow(100)]
    [DataRow(200)]
    public void CanceledRun_DoesNotAffectOtherRuns(int cancellationDelay)
    {
        const int numberOfShaders = 64;

        // The delay is also used in the shaders, so that each test case doesn't reuse shaders compiled by other ones
        string source = $$"""
            using ComputeSharp;
            using ComputeSharp.D2D1;
            using float4 = global::ComputeSharp.Float4;

            {{string.Join("\n", Enumerable.Range(0, numberOfShaders).Select(i => $$"""
                [D2DInputCount(0)]
                [D2DShaderProfile(D2D1ShaderProfile.PixelShader50)]
                [D2DGeneratedPixelShaderDescriptor]
                internal readonly partial struct MyShader{{i}}(float value) : ID2D1PixelShader
                {
                    public float4 Execute()
                    {
                        float result = value + {{cancellationDelay}};

                        for (int i = 0; i < 64; i++)
                        {
                            result = Hlsl.Sin((result * {{i}}) + i);
                        }

                        return result;
                    }
                }
                """))}}
            """;

        CSharpGeneratorTest<D2DPixelShaderDescriptorGenerator>.VerifyCancellation(source, TimeSpan.FromMilliseconds(cancellationDelay), numberOfShaders);
    }

    [TestMethod]
    public void AddedComment_DoesNotModifyOutput()
    {
        const string source = """
            using ComputeSharp;
            using ComputeSharp.D2D1;
            using float4 = global::ComputeSharp.Float4;

            [D2DInputCount(0)]
            [D2DGeneratedPixelShaderDescriptor]
            internal readonly partial struct MyShader : ID2D1PixelShader
            {
                public float4 Execute()
                {
                    return 0;
                }
            }
            """;

        const string updatedSource = """
            using ComputeSharp;
            using ComputeSharp.D2D1;
            using float4 = global::ComputeSharp.Float4;

            [D2DInputCount(0)]
            [D2DGeneratedPixelShaderDescriptor]
            internal readonly partial struct MyShader : ID2D1PixelShader
            {
                public float4 Execute()
                {
                    // Some dummy comment
                    return 0;
                }
            }
            """;

        // The model also has the task producing the diagnostics, which is always a new instance. That
        // is removed in the output step, so no sources are generated again regardless.
        CSharpGeneratorTest<D2DPixelShaderDescriptorGenerator>.VerifyIncrementalSteps(
            source,
            updatedSource,
            executeReason: IncrementalStepRunReason.Modified,
            diagnosticsReason: null,
            outputReason: IncrementalStepRunReason.Unchanged,
            diagnosticsSourceReason: null,
            sourceReason: IncrementalStepRunReason.Cached);
    }

    [TestMethod]
    public void AddedRequiresDoublePrecisionSupport_DoesNotModifyOutput()
    {
        const string source = """
            using ComputeSharp;
            using ComputeSharp.D2D1;
            using float4 = global::ComputeSharp.Float4;
            using double4 = global::ComputeSharp.Double4;

            [D2DInputCount(1)]
            [D2DShaderProfile(D2D1ShaderProfile.PixelShader50)]
            [D2DGeneratedPixelShaderDescriptor]
            internal readonly partial struct MyShader(double factor) : ID2D1PixelShader
            {
                public float4 Execute()
                {
                    return (float4)((double4)D2D.GetInput(0) * factor);
                }
            }
            """;

        const string updatedSource = """
            using ComputeSharp;
            using ComputeSharp.D2D1;
            using float4 = global::ComputeSharp.Float4;
            using double4 = global::ComputeSharp.Double4;

            [D2DInputCount(1)]
            [D2DRequiresDoublePrecisionSupport]
            [D2DShaderProfile(D2D1ShaderProfile.PixelShader50)]
            [D2DGeneratedPixelShaderDescriptor]
            internal readonly partial struct MyShader(double factor) : ID2D1PixelShader
            {
                public float4 Execute()
                {
                    return (float4)((double4)D2D.GetInput(0) * factor);
                }
            }
            """;

        CSharpGeneratorTest<D2DPixelShaderDescriptorGenerator>.VerifyIncrementalSteps(
            source,
            updatedSource,
            executeReason: IncrementalStepRunReason.Modified,
            diagnosticsReason: IncrementalStepRunReason.Modified,
            outputReason: IncrementalStepRunReason.Unchanged,
            diagnosticsSourceReason: IncrementalStepRunReason.Removed,
            sourceReason: IncrementalStepRunReason.Cached);
    }

    [TestMethod]
    public void RemovedRequiresDoublePrecisionSupport_DoesNotModifyOutputAndProducesDiagnostics()
    {
        const string source = """
            using ComputeSharp;
            using ComputeSharp.D2D1;
            using float4 = global::ComputeSharp.Float4;
            using double4 = global::ComputeSharp.Double4;

            [D2DInputCount(1)]
            [D2DRequiresDoublePrecisionSupport]
            [D2DShaderProfile(D2D1ShaderProfile.PixelShader50)]
            [D2DGeneratedPixelShaderDescriptor]
            internal readonly partial struct MyShader(double factor) : ID2D1PixelShader
            {
                public float4 Execute()
                {
                    return (float4)((double4)D2D.GetInput(0) * factor);
                }
            }
            """;

        const string updatedSource = """
            using ComputeSharp;
            using ComputeSharp.D2D1;
            using float4 = global::ComputeSharp.Float4;
            using double4 = global::ComputeSharp.Double4;

            [D2DInputCount(1)]
            [D2DShaderProfile(D2D1ShaderProfile.PixelShader50)]
            [D2DGeneratedPixelShaderDescriptor]
            internal readonly partial struct MyShader(double factor) : ID2D1PixelShader
            {
                public float4 Execute()
                {
                    return (float4)((double4)D2D.GetInput(0) * factor);
                }
            }
            """;

        CSharpGeneratorTest<D2DPixelShaderDescriptorGenerator>.VerifyIncrementalSteps(
            source,
            updatedSource,
            executeReason: IncrementalStepRunReason.Modified,
            diagnosticsReason: IncrementalStepRunReason.Modified,
            outputReason: IncrementalStepRunReason.Unchanged,
            diagnosticsSourceReason: IncrementalStepRunReason.New,
            sourceReason: IncrementalStepRunReason.Cached);
    }

    [TestMethod]
    public void AddedComment_WithDiagnostics_OnlyModifiesDiagnostics()
    {
        const string source = """
            using ComputeSharp;
            using ComputeSharp.D2D1;
            using float4 = global::ComputeSharp.Float4;

            [D2DInputCount(0)]
            [D2DShaderProfile(D2D1ShaderProfile.PixelShader50)]
            [D2DGeneratedPixelShaderDescriptor]
            internal readonly partial struct MyShader(float time) : ID2D1PixelShader
            {
                public float4 Execute()
                {
                    return (float)(time * 2.0);
                }
            }
            """;

        const string updatedSource = """
            using ComputeSharp;
            using ComputeSharp.D2D1;
            using float4 = global::ComputeSharp.Float4;

            [D2DInputCount(0)]
            [D2DShaderProfile(D2D1ShaderProfile.PixelShader50)]
            [D2DGeneratedPixelShaderDescriptor]
            internal readonly partial struct MyShader(float time) : ID2D1PixelShader
            {
                public float4 Execute()
                {
                    // Some dummy comment
                    return (float)(time * 2.0);
                }
            }
            """;

        // The diagnostics have to be updated, as their locations are in the new syntax tree
        CSharpGeneratorTest<D2DPixelShaderDescriptorGenerator>.VerifyIncrementalSteps(
            source,
            updatedSource,
            executeReason: IncrementalStepRunReason.Modified,
            diagnosticsReason: IncrementalStepRunReason.Modified,
            outputReason: IncrementalStepRunReason.Unchanged,
            diagnosticsSourceReason: IncrementalStepRunReason.Modified,
            sourceReason: IncrementalStepRunReason.Cached);
    }

    [TestMethod]
    public void AddedUnrelatedFile_WithDiagnostics_DoesNotModifyDiagnosticsOrOutput()
    {
        const string source = """
            using ComputeSharp;
            using ComputeSharp.D2D1;
            using float4 = global::ComputeSharp.Float4;

            [D2DInputCount(0)]
            [D2DShaderProfile(D2D1ShaderProfile.PixelShader50)]
            [D2DGeneratedPixelShaderDescriptor]
            internal readonly partial struct MyShader(float time) : ID2D1PixelShader
            {
                public float4 Execute()
                {
                    return (float)(time * 2.0);
                }
            }
            """;

        CSharpGeneratorTest<D2DPixelShaderDescriptorGenerator>.VerifyIncrementalSteps(
            source,
            source,
            executeReason: IncrementalStepRunReason.Modified,
            diagnosticsReason: IncrementalStepRunReason.Unchanged,
            outputReason: IncrementalStepRunReason.Unchanged,
            diagnosticsSourceReason: IncrementalStepRunReason.Cached,
            sourceReason: IncrementalStepRunReason.Cached,
            addedSource: "internal class Unrelated;");
    }
}