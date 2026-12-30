extern alias Core;

#if D2D1_TESTS || D2D1_WINUI_TESTS
#if D2D1_WINUI_TESTS
extern alias D2D1_WinUI;
#endif
extern alias D2D1;
#else
extern alias D3D12;
#endif

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Basic.Reference.Assemblies;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ComputeSharp.Tests.SourceGenerators.Helpers;

/// <summary>
/// A helper type to run source generator tests.
/// </summary>
/// <typeparam name="TGenerator">The type of generator to test.</typeparam>
internal static class CSharpGeneratorTest<TGenerator>
    where TGenerator : IIncrementalGenerator, new()
{
    /// <summary>
    /// Verifies the resulting diagnostics from a source generator.
    /// </summary>
    /// <param name="source">The input source to process.</param>
    /// <param name="diagnosticsIds">The expected diagnostics ids to be generated.</param>
    public static void VerifyDiagnostics(string source, params string[] diagnosticsIds)
    {
        RunGenerator(source, out Compilation compilation, out ImmutableArray<Diagnostic> diagnostics);

        Dictionary<string, Diagnostic> diagnosticMap = diagnostics.DistinctBy(diagnostic => diagnostic.Id).ToDictionary(diagnostic => diagnostic.Id);

        // Check that the diagnostics match
        Assert.IsTrue(diagnosticMap.Keys.ToHashSet().SetEquals(diagnosticsIds), $"Diagnostics didn't match. {string.Join(", ", diagnosticMap.Values)}");

        // If the compilation was supposed to succeed, ensure that no further errors were generated
        if (diagnosticsIds.Length == 0)
        {
            // Compute diagnostics for the final compiled output (just include errors)
            List<Diagnostic> outputCompilationDiagnostics = compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToList();

            Assert.IsTrue(outputCompilationDiagnostics.Count == 0, $"resultingIds: {string.Join(", ", outputCompilationDiagnostics)}");
        }
    }

    /// <summary>
    /// Verifies the resulting diagnostics from a source generator, including their locations.
    /// </summary>
    /// <param name="source">The input source to process.</param>
    /// <param name="isParallelShaderCompilationEnabled">The value of the MSBuild property to configure parallel shader compilation.</param>
    /// <param name="diagnostics">The expected diagnostics, with the (unique) text in <paramref name="source"/> each of them should be reported on.</param>
    public static void VerifyDiagnostics(
        string source,
        bool isParallelShaderCompilationEnabled,
        params (string Id, string LocationText)[] diagnostics)
    {
        RunGenerator(
            source,
            out _,
            out ImmutableArray<Diagnostic> actualDiagnostics,
            optionsProvider: CreateOptionsProvider(isParallelShaderCompilationEnabled));

        (string Id, TextSpan Span)[] expected = diagnostics.Select(item => (item.Id, new TextSpan(source.IndexOf(item.LocationText, StringComparison.Ordinal), item.LocationText.Length))).ToArray();
        (string Id, TextSpan Span)[] actual = actualDiagnostics.Select(diagnostic => (diagnostic.Id, diagnostic.Location.SourceSpan)).ToArray();

        CollectionAssert.AreEquivalent(expected, actual, $"Diagnostics didn't match. {string.Join(", ", actualDiagnostics)}");
    }

    /// <summary>
    /// Verifies the resulting sources produced by a source generator.
    /// </summary>
    /// <param name="source">The input source to process.</param>
    /// <param name="result">The expected source to be generated.</param>
    /// <param name="languageVersion">The language version to use to run the test.</param>
    public static void VerifySources(string source, (string Filename, string Source) result, LanguageVersion languageVersion = LanguageVersion.CSharp14)
    {
        RunGenerator(source, out Compilation compilation, out ImmutableArray<Diagnostic> diagnostics, languageVersion);

        // Ensure that no diagnostics were generated
        CollectionAssert.AreEquivalent(Array.Empty<Diagnostic>(), diagnostics);

        // Update the assembly version using the version from the assembly of the input generators.
        // This allows the tests to not need updates whenever the version of the MVVM Toolkit changes.
        string expectedText = result.Source.Replace("<ASSEMBLY_VERSION>", $"\"{typeof(TGenerator).Assembly.GetName().Version}\"");
        string actualText = compilation.SyntaxTrees.Single(tree => Path.GetFileName(tree.FilePath) == result.Filename).ToString();

        Assert.AreEqual(expectedText, actualText);
    }

    /// <summary>
    /// Verifies the incremental generator steps for a given source generator, both with and without parallel shader compilation.
    /// </summary>
    /// <param name="source">The input source to process.</param>
    /// <param name="updatedSource">The updated source to process.</param>
    /// <param name="executeReason">The reason for the first <c>"Execute"</c> step.</param>
    /// <param name="diagnosticsReason">The reason for the <c>"Diagnostics"</c> step.</param>
    /// <param name="outputReason">The reason for the <c>"Output"</c> step.</param>
    /// <param name="diagnosticsSourceReason">The reason for the output step for the diagnostics.</param>
    /// <param name="sourceReason">The reason for the final output source.</param>
    /// <param name="addedSource">The source for a separate file to add for the second run, if any.</param>
    /// <param name="languageVersion">The language version to use to run the test.</param>
    public static void VerifyIncrementalSteps(
        string source,
        string updatedSource,
        IncrementalStepRunReason executeReason,
        IncrementalStepRunReason? diagnosticsReason,
        IncrementalStepRunReason outputReason,
        IncrementalStepRunReason? diagnosticsSourceReason,
        IncrementalStepRunReason sourceReason,
        string? addedSource = null,
        LanguageVersion languageVersion = LanguageVersion.CSharp14)
    {
        foreach (bool isParallelShaderCompilationEnabled in (bool[])[false, true])
        {
            VerifyIncrementalSteps(
                source,
                updatedSource,
                executeReason,
                diagnosticsReason,
                outputReason,
                diagnosticsSourceReason,
                sourceReason,
                addedSource,
                languageVersion,
                isParallelShaderCompilationEnabled);
        }
    }

    /// <summary>
    /// Verifies the incremental generator steps for a given source generator.
    /// </summary>
    /// <param name="source">The input source to process.</param>
    /// <param name="updatedSource">The updated source to process.</param>
    /// <param name="executeReason">The reason for the first <c>"Execute"</c> step.</param>
    /// <param name="diagnosticsReason">The reason for the <c>"Diagnostics"</c> step.</param>
    /// <param name="outputReason">The reason for the <c>"Output"</c> step.</param>
    /// <param name="diagnosticsSourceReason">The reason for the output step for the diagnostics.</param>
    /// <param name="sourceReason">The reason for the final output source.</param>
    /// <param name="addedSource">The source for a separate file to add for the second run, if any.</param>
    /// <param name="languageVersion">The language version to use to run the test.</param>
    /// <param name="isParallelShaderCompilationEnabled">The value of the MSBuild property to configure parallel shader compilation.</param>
    private static void VerifyIncrementalSteps(
        string source,
        string updatedSource,
        IncrementalStepRunReason executeReason,
        IncrementalStepRunReason? diagnosticsReason,
        IncrementalStepRunReason outputReason,
        IncrementalStepRunReason? diagnosticsSourceReason,
        IncrementalStepRunReason sourceReason,
        string? addedSource,
        LanguageVersion languageVersion,
        bool isParallelShaderCompilationEnabled)
    {
        Compilation compilation = CreateCompilation(source, languageVersion);

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: (ISourceGenerator[])[new TGenerator().AsSourceGenerator()],
            optionsProvider: CreateOptionsProvider(isParallelShaderCompilationEnabled),
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

        // Run the generator on the initial sources
        driver = driver.RunGenerators(compilation);

        // Update the compilation by replacing the source (if it's the same, the original syntax tree is preserved)
        if (updatedSource != source)
        {
            compilation = compilation.ReplaceSyntaxTree(
                compilation.SyntaxTrees.First(),
                CSharpSyntaxTree.ParseText(updatedSource, CSharpParseOptions.Default.WithLanguageVersion(languageVersion)));
        }

        // Also add the separate source, if requested
        if (addedSource is not null)
        {
            compilation = compilation.AddSyntaxTrees(
                CSharpSyntaxTree.ParseText(addedSource, CSharpParseOptions.Default.WithLanguageVersion(languageVersion)));
        }

        // Run the generators again on the updated source
        driver = driver.RunGenerators(compilation);

        GeneratorRunResult result = driver.GetRunResult().Results.Single();

        // Get the generated sources and validate them. We have two possible cases: if no diagnostics
        // are produced, then just the output source node is triggered. Otherwise, we'll also have one
        // output node which is used to emit the gathered diagnostics from the initial transform step.
        if (diagnosticsSourceReason is not null)
        {
            Assert.AreEqual(
                expected: 2,
                actual:
                    result.TrackedOutputSteps
                    .SelectMany(outputStep => outputStep.Value)
                    .SelectMany(output => output.Outputs)
                    .Count());

            // The "Diagnostics" name has one more parent compared to "Output", because it also
            // has one extra Where(...) call on the node (used to filter out empty diagnostics).
            Assert.AreEqual(
                expected: diagnosticsSourceReason,
                actual:
                    result.TrackedOutputSteps
                    .Single().Value
                    .Single(run => run.Inputs[0].Source.Inputs[0].Source.Name == "Diagnostics")
                    .Outputs.Single().Reason);

            Assert.AreEqual(
                expected: sourceReason,
                actual:
                    result.TrackedOutputSteps
                    .Single().Value
                    .Single(run => run.Inputs[0].Source.Name == "Output")
                    .Outputs.Single().Reason);
        }
        else
        {
            (object Value, IncrementalStepRunReason Reason)[] sourceOuputs =
                result.TrackedOutputSteps
                .SelectMany(outputStep => outputStep.Value)
                .SelectMany(output => output.Outputs)
                .ToArray();

            Assert.AreEqual(1, sourceOuputs.Length);
            Assert.AreEqual(sourceReason, sourceOuputs[0].Reason);
        }

        Assert.AreEqual(executeReason, result.TrackedSteps["Execute"].Single().Outputs[0].Reason);
        Assert.AreEqual(outputReason, result.TrackedSteps["Output"].Single().Outputs[0].Reason);

        // Check the diagnostics reason, which might not be present
        if (diagnosticsReason is not null)
        {
            Assert.AreEqual(diagnosticsReason, result.TrackedSteps["Diagnostics"].Single().Outputs[0].Reason);
        }
        else
        {
            Assert.IsFalse(result.TrackedSteps.ContainsKey("Diagnostics"));
        }
    }

    /// <summary>
    /// Verifies that canceling a run with parallel shader compilation doesn't affect other ones on the same source, either concurrent or following.
    /// </summary>
    /// <param name="source">The input source to process.</param>
    /// <param name="cancellationDelay">The delay before canceling the first run.</param>
    /// <param name="generatedSourcesCount">The expected number of generated sources.</param>
    public static void VerifyCancellation(
        string source,
        TimeSpan cancellationDelay,
        int generatedSourcesCount)
    {
        Compilation compilation = CreateCompilation(source);

        void Run(CancellationToken token)
        {
            GeneratorDriver driver =
                CSharpGeneratorDriver.Create(new TGenerator())
                .WithUpdatedParseOptions(compilation.SyntaxTrees.First().Options)
                .WithUpdatedAnalyzerConfigOptions(CreateOptionsProvider(isParallelShaderCompilationEnabled: true));

            GeneratorRunResult result = driver.RunGenerators(compilation, token).GetRunResult().Results.Single();

            Assert.IsNull(result.Exception);
            Assert.AreEqual(0, result.Diagnostics.Length);
            Assert.AreEqual(generatedSourcesCount, result.GeneratedSources.Length);
        }

        using CancellationTokenSource cancellationTokenSource = new();

        Task canceledRun = Task.Run(() => Run(cancellationTokenSource.Token));
        Task concurrentRun = Task.Run(() => Run(CancellationToken.None));

        cancellationTokenSource.CancelAfter(cancellationDelay);

        // The first run might also just complete, if it's fast enough
        try
        {
            canceledRun.GetAwaiter().GetResult();
        }
        catch (OperationCanceledException)
        {
        }

        concurrentRun.GetAwaiter().GetResult();

        Run(CancellationToken.None);
    }

    /// <summary>
    /// Creates the analyzer config options to configure parallel shader compilation.
    /// </summary>
    /// <param name="isParallelShaderCompilationEnabled">The value of the MSBuild property to configure parallel shader compilation.</param>
    /// <returns>The resulting <see cref="AnalyzerConfigOptionsProvider"/> object.</returns>
    private static AnalyzerConfigOptionsProvider CreateOptionsProvider(bool isParallelShaderCompilationEnabled)
    {
        return new GlobalOptionsProvider("build_property.ComputeSharpEnableParallelShaderCompilation", isParallelShaderCompilationEnabled.ToString());
    }

    /// <summary>
    /// Creates a compilation from a given source.
    /// </summary>
    /// <param name="source">The input source to process.</param>
    /// <param name="languageVersion">The language version to use to run the test.</param>
    /// <returns>The resulting <see cref="Compilation"/> object.</returns>
    private static CSharpCompilation CreateCompilation(string source, LanguageVersion languageVersion = LanguageVersion.CSharp14)
    {
        // Get all assembly references for the .NET TFM and ComputeSharp
        MetadataReference[] metadataReferences =
        [
            .. Net100.References.All,
            MetadataReference.CreateFromFile(typeof(Core::ComputeSharp.Hlsl).Assembly.Location),
#if D2D1_TESTS || D2D1_WINUI_TESTS
#if D2D1_WINUI_TESTS
            MetadataReference.CreateFromFile(typeof(D2D1_WinUI::ComputeSharp.D2D1.WinUI.CanvasEffect).Assembly.Location),
#endif
            MetadataReference.CreateFromFile(typeof(D2D1::ComputeSharp.D2D1.ID2D1PixelShader).Assembly.Location)
#else
            MetadataReference.CreateFromFile(typeof(D3D12::ComputeSharp.IComputeShader).Assembly.Location)
#endif
        ];

        // Parse the source text
        SyntaxTree sourceTree = CSharpSyntaxTree.ParseText(
            source,
            CSharpParseOptions.Default.WithLanguageVersion(languageVersion));

        // Create the original compilation
        return CSharpCompilation.Create(
            "original",
            (SyntaxTree[])[sourceTree],
            metadataReferences,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
    }

    /// <summary>
    /// Runs a generator and gathers the output results.
    /// </summary>
    /// <param name="source">The input source to process.</param>
    /// <param name="compilation"><inheritdoc cref="GeneratorDriver.RunGeneratorsAndUpdateCompilation" path="/param[@name='outputCompilation']/node()"/></param>
    /// <param name="diagnostics"><inheritdoc cref="GeneratorDriver.RunGeneratorsAndUpdateCompilation" path="/param[@name='diagnostics']/node()"/></param>
    /// <param name="languageVersion">The language version to use to run the test.</param>
    /// <param name="optionsProvider">The analyzer config options to use to run the test, if any.</param>
    private static void RunGenerator(
        string source,
        out Compilation compilation,
        out ImmutableArray<Diagnostic> diagnostics,
        LanguageVersion languageVersion = LanguageVersion.CSharp14,
        AnalyzerConfigOptionsProvider? optionsProvider = null)
    {
        Compilation originalCompilation = CreateCompilation(source, languageVersion);

        // Create the generator driver with the D2D shader generator
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new TGenerator()).WithUpdatedParseOptions(originalCompilation.SyntaxTrees.First().Options);

        if (optionsProvider is not null)
        {
            driver = driver.WithUpdatedAnalyzerConfigOptions(optionsProvider);
        }

        // Run all source generators on the input source code
        _ = driver.RunGeneratorsAndUpdateCompilation(originalCompilation, out compilation, out diagnostics);
    }
}

/// <summary>
/// An <see cref="AnalyzerConfigOptionsProvider"/> with a single global option.
/// </summary>
/// <param name="key">The key of the global option.</param>
/// <param name="value">The value of the global option.</param>
file sealed class GlobalOptionsProvider(string key, string value) : AnalyzerConfigOptionsProvider
{
    /// <inheritdoc/>
    public override AnalyzerConfigOptions GlobalOptions { get; } = new Options(key, value);

    /// <inheritdoc/>
    public override AnalyzerConfigOptions GetOptions(SyntaxTree tree)
    {
        return GlobalOptions;
    }

    /// <inheritdoc/>
    public override AnalyzerConfigOptions GetOptions(AdditionalText textFile)
    {
        return GlobalOptions;
    }

    /// <summary>
    /// The <see cref="AnalyzerConfigOptions"/> implementation with a single option.
    /// </summary>
    /// <param name="key">The key of the option.</param>
    /// <param name="value">The value of the option.</param>
    private sealed class Options(string key, string value) : AnalyzerConfigOptions
    {
        /// <inheritdoc/>
        public override bool TryGetValue(string requestedKey, [NotNullWhen(true)] out string? result)
        {
            result = KeyComparer.Equals(requestedKey, key) ? value : null;

            return result is not null;
        }
    }
}
