using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Xml;

namespace XmlFormatter.CommandLine;

internal class ConsoleProgram
{
    private static readonly JsonSerializerOptions JsonSerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    // Callers exchange UTF-8 with the CLI. The console's encoding is often a legacy code page on Windows.
    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

    private static async Task Main(string[] _)
    {
        string inputString;

        using (StreamReader reader = new(Console.OpenStandardInput(), Utf8WithoutBom))
        {
            inputString = await reader.ReadToEndAsync().ConfigureAwait(false);
        }

        if (string.IsNullOrEmpty(inputString))
        {
            throw new Exception("Unable to read text");
        }

        try
        {
            var jsonInputDto = JsonSerializer.Deserialize<JsonInputDto?>(inputString, options: JsonSerializerOptions);
            if (jsonInputDto is null || string.IsNullOrWhiteSpace(jsonInputDto.Value.Xml))
            {
                throw new Exception("Unable to parse file");
            }

            var formatter = new Formatter();
            using StreamWriter writer = new(Console.OpenStandardOutput(), Utf8WithoutBom);

            switch (jsonInputDto.Value.ActionKind)
            {
                case FormattingActionKind.Format:
                    writer.Write(formatter.Format(jsonInputDto.Value.Xml, jsonInputDto.Value.FormattingOptions));
                    break;
                case FormattingActionKind.Minimize:
                    writer.Write(formatter.Minimize(jsonInputDto.Value.Xml, jsonInputDto.Value.FormattingOptions));
                    break;
                case FormattingActionKind.Unsupported:
                default:
                    throw new Exception("Unsupported action");
            }
        }
        catch (XmlException xmlException)
        {
            throw new Exception($"{xmlException.Message}");
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex.Message);
            throw;
        }
    }
}
