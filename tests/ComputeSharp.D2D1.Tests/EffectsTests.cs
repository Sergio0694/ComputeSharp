using System.IO;
using System.Reflection;
using ComputeSharp.D2D1.Interop;
using ComputeSharp.D2D1.Tests.Effects;
using ComputeSharp.D2D1.Tests.Helpers;
using ComputeSharp.Tests.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ComputeSharp.D2D1.Tests;

[TestClass]
public class EffectsTests
{
    [TestMethod]
    public void Invert()
    {
        D2D1TestRunner.RunAndCompareShader(new InvertEffect(), null, "Landscape.png", "Landscape_Inverted.png");
    }

    [TestMethod]
    public void InvertWithThreshold()
    {
        D2D1TestRunner.RunAndCompareShader(new InvertWithThresholdEffect(1), null, "Landscape.png", "Landscape_Inverted.png");
    }

    [TestMethod]
    public void InvertWithUserTypeWithConstructor()
    {
        D2D1TestRunner.RunAndCompareShader(new InvertWithUserTypeWithConstructorEffect(), null, "Landscape.png", "Landscape_Inverted.png");
    }

    [TestMethod]
    public void InvertWithUserTypeAndMutuallyInvokingMethods()
    {
        D2D1TestRunner.RunAndCompareShader(new InvertWithUserTypeAndMutuallyInvokingMethods(), null, "Landscape.png", "Landscape_Inverted.png");
    }

    [TestMethod]
    public void Pixelate()
    {
        D2D1TestRunner.RunAndCompareShader(
            new PixelateEffect(new PixelateEffect.Constants(1280, 840, 16)),
            D2D1DrawTransformMapper<PixelateEffect>.Inflate(16),
            "Landscape.png",
            "Landscape_Pixelate.png");
    }

    [TestMethod]
    public void ZonePlate()
    {
        D2D1TestRunner.RunAndCompareShader(new ZonePlateEffect(1280, 720, 800), 1280, 720, "ZonePlate.png");
    }

    [TestMethod]
    public void CheckerboardClip()
    {
        D2D1TestRunner.RunAndCompareShader(new CheckerboardClipEffect(32), null, "Landscape.png", "Landscape_CheckerboardClip.png");
    }

    [TestMethod]
    [DataRow(8, 1, "Landscape")]
    [DataRow(32, 3, "Landscape")]
    [DataRow(80, 1, "City")]
    [DataRow(80, 2, "City")]
    public void BokehBlur(int radius, int numberOfComponents, string filename)
    {
        string assetsPath = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!, "Assets");
        string temporaryPath = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!, "temp");
        string sourcePath = Path.Combine(assetsPath, Path.ChangeExtension(filename, "png"));
        string destinationPath = Path.Combine(temporaryPath, Path.ChangeExtension($"{filename}_{radius}_{numberOfComponents}", "png"));

        _ = Directory.CreateDirectory(temporaryPath);

        Image expected = BlurHelper.BokehBlur(Image.LoadAsRgba32(sourcePath), radius, numberOfComponents);

        new BokehBlurEffect(radius, numberOfComponents).ApplyEffect(sourcePath, destinationPath);

        TolerantImageComparer.AssertEqual(expected, Image.LoadAsRgba32(destinationPath), 0.00002f);
    }
}