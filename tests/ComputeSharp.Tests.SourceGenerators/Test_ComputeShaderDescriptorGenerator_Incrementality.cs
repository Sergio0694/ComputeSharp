using ComputeSharp.SourceGenerators;
using ComputeSharp.Tests.SourceGenerators.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ComputeSharp.Tests.SourceGenerators;

[TestClass]
public class Test_ComputeShaderDescriptorGenerator_Incrementality
{
    [TestMethod]
    public void AddedStatement_ModifiesOutput()
    {
        const string source = """
            using ComputeSharp;

            [ThreadGroupSize(DefaultThreadGroupSizes.X)]
            [GeneratedComputeShaderDescriptor]
            internal readonly partial struct MyShader : IComputeShader
            {
                private readonly ReadWriteBuffer<float> buffer;

                public void Execute()
                {
                }
            }
            """;

        const string updatedSource = """
            using ComputeSharp;

            [ThreadGroupSize(DefaultThreadGroupSizes.X)]
            [GeneratedComputeShaderDescriptor]
            internal readonly partial struct MyShader : IComputeShader
            {
                private readonly ReadWriteBuffer<float> buffer;

                public void Execute()
                {
                    buffer[ThreadIds.X] *= 2.0;
                }
            }
            """;

        CSharpGeneratorTest<ComputeShaderDescriptorGenerator>.VerifyIncrementalSteps(
            source,
            updatedSource,
            executeReason: IncrementalStepRunReason.Modified,
            diagnosticsReason: null,
            outputReason: IncrementalStepRunReason.Modified,
            diagnosticsSourceReason: null,
            sourceReason: IncrementalStepRunReason.Modified);
    }

    [TestMethod]
    public void AddedComment_DoesNotModifyOutput()
    {
        const string source = """
            using ComputeSharp;

            [ThreadGroupSize(DefaultThreadGroupSizes.X)]
            [GeneratedComputeShaderDescriptor]
            internal readonly partial struct MyShader : IComputeShader
            {
                private readonly ReadWriteBuffer<float> buffer;

                public void Execute()
                {
                }
            }
            """;

        const string updatedSource = """
            using ComputeSharp;

            [ThreadGroupSize(DefaultThreadGroupSizes.X)]
            [GeneratedComputeShaderDescriptor]
            internal readonly partial struct MyShader : IComputeShader
            {
                private readonly ReadWriteBuffer<float> buffer;

                public void Execute()
                {
                    // Some dummy comment
                }
            }
            """;

        // The model also has the task producing the diagnostics, which is always a new instance. That
        // is removed in the output step, so no sources are generated again regardless.
        CSharpGeneratorTest<ComputeShaderDescriptorGenerator>.VerifyIncrementalSteps(
            source,
            updatedSource,
            executeReason: IncrementalStepRunReason.Modified,
            diagnosticsReason: null,
            outputReason: IncrementalStepRunReason.Unchanged,
            diagnosticsSourceReason: null,
            sourceReason: IncrementalStepRunReason.Cached);
    }

    [TestMethod]
    public void AddedComment_WithDiagnostics_OnlyModifiesDiagnostics()
    {
        const string source = """
            using ComputeSharp;

            [ThreadGroupSize(DefaultThreadGroupSizes.X)]
            [GeneratedComputeShaderDescriptor]
            internal readonly partial struct MyShader(ReadWriteBuffer<float> buffer, float time) : IComputeShader
            {
                public void Execute()
                {
                    buffer[ThreadIds.X] = (float)Hlsl.Abs(time * 2.0);
                }
            }
            """;

        const string updatedSource = """
            using ComputeSharp;

            [ThreadGroupSize(DefaultThreadGroupSizes.X)]
            [GeneratedComputeShaderDescriptor]
            internal readonly partial struct MyShader(ReadWriteBuffer<float> buffer, float time) : IComputeShader
            {
                public void Execute()
                {
                    // Some dummy comment
                    buffer[ThreadIds.X] = (float)Hlsl.Abs(time * 2.0);
                }
            }
            """;

        // The diagnostics have to be updated, as their locations are in the new syntax tree
        CSharpGeneratorTest<ComputeShaderDescriptorGenerator>.VerifyIncrementalSteps(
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

            [ThreadGroupSize(DefaultThreadGroupSizes.X)]
            [GeneratedComputeShaderDescriptor]
            internal readonly partial struct MyShader(ReadWriteBuffer<float> buffer, float time) : IComputeShader
            {
                public void Execute()
                {
                    buffer[ThreadIds.X] = (float)Hlsl.Abs(time * 2.0);
                }
            }
            """;

        CSharpGeneratorTest<ComputeShaderDescriptorGenerator>.VerifyIncrementalSteps(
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