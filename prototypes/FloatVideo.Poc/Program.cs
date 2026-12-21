using System.Text;

using FloatVideo.Poc.Services;

Console.OutputEncoding = Encoding.UTF8;

Console.WriteLine("================================");
Console.WriteLine(" FloatVideo - Opacity Test");
Console.WriteLine(" Version: 0.1.0");
Console.WriteLine("================================");

var windowManager = new WindowManager();

var windows =
    windowManager.GetPictureInPictureWindows();

if (windows.Count != 1)
{
    Console.WriteLine(
        $"Ventanas PiP encontradas: {windows.Count}"
    );

    Console.WriteLine(
        "Debe existir exactamente una ventana PiP."
    );

    return;
}

var window = windows[0];

Console.WriteLine();
Console.WriteLine($"Título: {window.Title}");
Console.WriteLine($"Clase: {window.ClassName}");
Console.WriteLine($"Proceso: {window.ProcessName}");
Console.WriteLine($"PID: {window.ProcessId}");
Console.WriteLine($"Handle: 0x{window.Handle.ToInt64():X}");

Console.WriteLine();
Console.WriteLine("Opacidad de prueba: 50%");
Console.WriteLine("Duración: 15 segundos");

Console.WriteLine(
    "Escribe SI para comenzar la prueba:"
);

if (Console.ReadLine()?.Trim() != "SI")
{
    Console.WriteLine("Prueba cancelada.");
    return;
}

using var cancellation = new CancellationTokenSource();

Console.CancelKeyPress += (_, args) =>
{
    args.Cancel = true;
    cancellation.Cancel();
};

try
{
    var opacityManager = new OpacityManager();

    await opacityManager.PreviewAsync(
        window,
        percentage: 50,
        seconds: 15,
        cancellationToken: cancellation.Token
    );
}
catch (OperationCanceledException)
{
    Console.WriteLine("Prueba interrumpida.");
}
catch (Exception ex)
{
    Console.WriteLine($"Error: {ex.Message}");
}

Console.WriteLine("Prueba finalizada.");