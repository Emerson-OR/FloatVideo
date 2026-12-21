using System.Buffers.Binary;
using System.Text.Json;

using FloatVideo.Poc.Services;

Stream input = Console.OpenStandardInput();
Stream output = Console.OpenStandardOutput();

// Evita que los mensajes de diagnóstico interfieran
// con el protocolo Native Messaging.
Console.SetOut(Console.Error);

try
{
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
                request.RootElement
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

static async Task<object> HandleRequestAsync(
    JsonElement request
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

        case "previewOpacity":

            if (
                !request.TryGetProperty(
                    "opacity",
                    out var opacityElement
                ) ||
                opacityElement.ValueKind != JsonValueKind.Number ||
                !opacityElement.TryGetInt32(out int opacity) ||
                opacity < 5 ||
                opacity > 100
            )
            {
                return new
                {
                    ok = false,
                    error = "Opacity must be between 5 and 100."
                };
            }

            var windowManager = new WindowManager();

            var windows =
                windowManager.GetPictureInPictureWindows();

            if (windows.Count != 1)
            {
                return new
                {
                    ok = false,
                    error = "Exactly one PiP window is required."
                };
            }

            var opacityManager = new OpacityManager();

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

        default:
            return new
            {
                ok = false,
                error = "Unknown action."
            };
    }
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

    await input.ReadExactlyAsync(payload.AsMemory());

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