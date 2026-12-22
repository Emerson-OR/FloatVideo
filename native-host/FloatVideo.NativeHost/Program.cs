using System.Buffers.Binary;
using System.Text.Json;

using FloatVideo.Poc.Services;

Stream input = Console.OpenStandardInput();
Stream output = Console.OpenStandardOutput();

Console.SetOut(Console.Error);

// Una instancia durante toda la conexion.
var opacityManager = new OpacityManager();
var overlay = new FloatingMenuOverlay(opacityManager);

try
{
    overlay.Start();
    while (true)
    {
        using JsonDocument? request =
            await ReadMessageAsync(input);

        if (request is null)
        {
            break;
        }

        object response;

        try
        {
            response = await HandleRequestAsync(
                request.RootElement,
                opacityManager
            );
        }
        catch (Exception ex)
        {
            response = new
            {
                ok = false,
                error = ex.Message
            };
        }

        await WriteMessageAsync(output, response);
    }
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.Message);
}
finally
{
    overlay.Dispose();
    try
    {
        opacityManager.RestoreOpacity();
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine(
            $"Restoration error: {ex.Message}"
        );
    }
}

static async Task<object> HandleRequestAsync(
    JsonElement request,
    OpacityManager opacityManager
)
{
    if (
        request.ValueKind != JsonValueKind.Object ||
        !request.TryGetProperty("action", out var actionElement) ||
        actionElement.ValueKind != JsonValueKind.String
    )
    {
        return new
        {
            ok = false,
            error = "Invalid request."
        };
    }

    string? action = actionElement.GetString();

    switch (action)
    {
        case "ping":
            return new
            {
                ok = true,
                action = "pong",
                version = "0.1.0",
                host = "FloatVideo.NativeHost"
            };

        case "getStatus":
        case "getOpacity":
            return BuildStatus(
                opacityManager,
                action
            );

        case "setOpacity":
        {
            if (!TryReadOpacity(
                request,
                minimum: 10,
                out int opacity))
            {
                return new
                {
                    ok = false,
                    error = "Opacity must be between 10 and 100."
                };
            }

            opacityManager.SetOpacity(opacity);

            return BuildStatus(
                opacityManager,
                "setOpacity"
            );
        }

        case "restoreOpacity":
        {
            bool restored =
                opacityManager.RestoreOpacity();

            return new
            {
                ok = true,
                action = "restoreOpacity",
                restored,
                active = false
            };
        }

        case "previewOpacity":
        {
            if (!TryReadOpacity(
                request,
                minimum: 5,
                out int opacity))
            {
                return new
                {
                    ok = false,
                    error = "Opacity must be between 5 and 100."
                };
            }

            var windows = new WindowManager()
                .GetPictureInPictureWindows();

            if (windows.Count != 1)
            {
                return new
                {
                    ok = false,
                    windowCount = windows.Count,
                    error = "Exactly one PiP window is required."
                };
            }

            await opacityManager.PreviewAsync(
                windows[0],
                percentage: opacity,
                seconds: 15
            );

            return new
            {
                ok = true,
                action = "previewFinished",
                opacity
            };
        }

        default:
            return new
            {
                ok = false,
                error = "Unknown action."
            };
    }
}

static object BuildStatus(
    OpacityManager opacityManager,
    string action
)
{
    var status = opacityManager.GetStatus();

    return new
    {
        ok = true,
        action,
        windowCount = status.WindowCount,
        active = status.Active,
        canControl = status.CanControl,
        opacity = status.Opacity
    };
}

static bool TryReadOpacity(
    JsonElement request,
    int minimum,
    out int opacity
)
{
    opacity = 0;

    return request.TryGetProperty(
               "opacity",
               out var element
           ) &&
           element.ValueKind == JsonValueKind.Number &&
           element.TryGetInt32(out opacity) &&
           opacity >= minimum &&
           opacity <= 100;
}

static async Task<JsonDocument?> ReadMessageAsync(
    Stream input
)
{
    byte[] header = new byte[4];

    int bytesRead = await input.ReadAsync(
        header.AsMemory()
    );

    if (bytesRead == 0)
    {
        return null;
    }

    await input.ReadExactlyAsync(
        header.AsMemory(bytesRead)
    );

    uint length =
        BinaryPrimitives.ReadUInt32LittleEndian(header);

    if (length == 0 || length > 16384)
    {
        throw new InvalidDataException(
            "Invalid message length."
        );
    }

    byte[] payload = new byte[(int)length];

    await input.ReadExactlyAsync(
        payload.AsMemory()
    );

    return JsonDocument.Parse(payload);
}

static async Task WriteMessageAsync(
    Stream output,
    object response
)
{
    byte[] payload =
        JsonSerializer.SerializeToUtf8Bytes(response);

    byte[] header = new byte[4];

    BinaryPrimitives.WriteUInt32LittleEndian(
        header,
        (uint)payload.Length
    );

    await output.WriteAsync(header.AsMemory());
    await output.WriteAsync(payload.AsMemory());
    await output.FlushAsync();
}
