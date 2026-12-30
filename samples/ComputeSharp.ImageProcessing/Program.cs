using System;
using System.IO;
using System.Reflection;
using ComputeSharp;
using ComputeSharp.BokehBlur.Processors;

string path = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!, "city.jpg");

// Apply a series of processors and save the results
foreach ((string Name, Action<ReadWriteTexture2D<Rgba32, float4>> Apply) effect in new (string Name, Action<ReadWriteTexture2D<Rgba32, float4>> Apply)[]
{
    ("bokeh", new HlslBokehBlurProcessor(80, 2).Apply),
    ("gaussian", new HlslGaussianBlurProcessor(80).Apply)
})
{
    Console.WriteLine(">> Loading image");

    using ReadWriteTexture2D<Rgba32, float4> texture = GraphicsDevice.GetDefault().LoadReadWriteTexture2D<Rgba32, float4>(path);

    Console.WriteLine($">> Applying {effect.Name}");

    effect.Apply(texture);

    Console.WriteLine($">> Saving {effect.Name} to disk");

    string targetPath = Path.GetDirectoryName(path)!;

    while (Path.GetFileName(targetPath) != "ComputeSharp.ImageProcessing")
    {
        targetPath = Path.GetDirectoryName(targetPath)!;
    }

    targetPath = Path.Combine(targetPath, $"{Path.GetFileNameWithoutExtension(path)}_{effect.Name}{Path.GetExtension(path)}");

    texture.Save(targetPath);
}