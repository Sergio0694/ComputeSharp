using ComputeSharp.D2D1.SourceGenerators;
using ComputeSharp.Tests.SourceGenerators.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ComputeSharp.D2D1.Tests.SourceGenerators;

[TestClass]
public class Test_D2DPixelShaderSourceGenerator_Diagnostics
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ShaderCompilationDiagnostics_HaveCorrectLocations(bool isParallelShaderCompilationEnabled)
    {
        // Use a different HLSL source in each case, so that the results are not already in the cache
        string value = isParallelShaderCompilationEnabled ? "2" : "3";
        string source = $$""""
            using System;
            using ComputeSharp;
            using ComputeSharp.D2D1;

            partial class C
            {
                [D2DPixelShaderSource("""
                    #define D2D_INPUT_COUNT 0

                    #include "d2d1effecthelpers.hlsli"

                    D2D_PS_ENTRY(Execute)
                    {
                        return {{value}};
                    }
                    """)]
                [D2DShaderProfile(D2D1ShaderProfile.PixelShader50)]
                [D2DCompileOptions(D2D1CompileOptions.Default)]
                static partial ReadOnlySpan<byte> ValidShader();

                [D2DPixelShaderSource("""
                    #define D2D_INPUT_COUNT 0

                    #include "d2d1effecthelpers.hlsli"

                    D2D_PS_ENTRY(Execute)
                    {
                        return missing{{value}};
                    }
                    """)]
                [D2DShaderProfile(D2D1ShaderProfile.PixelShader50)]
                [D2DCompileOptions(D2D1CompileOptions.Default)]
                static partial ReadOnlySpan<byte> FailingShader();
            }
            """";

        CSharpGeneratorTest<D2DPixelShaderSourceGenerator>.VerifyDiagnostics(
            source,
            isParallelShaderCompilationEnabled,
            ("CMPSD2D0054", "FailingShader"));
    }
}
