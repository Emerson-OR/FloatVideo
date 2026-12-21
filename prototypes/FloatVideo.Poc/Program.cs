using System.Text;
using FloatVideo.Poc.Services;

Console.OutputEncoding = Encoding.UTF8;

Console.WriteLine("================================");
Console.WriteLine(" FloatVideo - Proof of Concept");
Console.WriteLine(" Version: 0.1.0");
Console.WriteLine("================================");
Console.WriteLine();

var windowManager = new WindowManager();
var windows = windowManager.GetOperaWindows();

if (windows.Count == 0)
{
    Console.WriteLine("No se encontraron ventanas de Opera.");
    return;
}

Console.WriteLine($"Ventanas encontradas: {windows.Count}");
Console.WriteLine();

foreach (var window in windows)
{
    Console.WriteLine("--------------------------------");

    Console.WriteLine(
        $"Handle: 0x{window.Handle.ToInt64():X}"
    );

    Console.WriteLine($"Title: {window.Title}");
    Console.WriteLine($"Class: {window.ClassName}");
    Console.WriteLine($"Process ID: {window.ProcessId}");
    Console.WriteLine($"Process: {window.ProcessName}");
}

Console.WriteLine("--------------------------------");
Console.WriteLine("Detección finalizada.");