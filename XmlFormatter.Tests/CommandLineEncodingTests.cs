using System.Text;

namespace XmlFormatter.Tests;

/// <summary>
/// The CLI's stdin and stdout are UTF-8 without a BOM, whatever the console's encoding is.
///
/// Runs the CLI as a separate process under an explicit code page and compares raw bytes: in a
/// UTF-8 console, or after decoding, the corruption these tests cover is invisible.
/// </summary>
public class CommandLineEncodingTests
{
    private const int LegacyCodePage = 437;
    private const int Utf8CodePage = 65001;

    // u-umlaut, e-acute, e + combining acute, two ideographs, an emoji and a NBSP.
    private const string NonAscii = "\u00FC \u00E9 e\u0301 \u65E5\u672C \uD83D\uDE00 x\u00A0y";

    // Without the reference, reading and writing in the same wrong code page would cancel out.
    private const string Document = $"<r a='{NonAscii}'><!--{NonAscii}--><t>{NonAscii}&#252;</t><c><![CDATA[{NonAscii}]]></c></r>";

    [Theory]
    [InlineData(LegacyCodePage)]
    [InlineData(Utf8CodePage)]
    public async Task Format_keeps_non_ascii_characters(int codePage)
    {
        var expected = new Formatter().Format(Document, TestOptions.NoDeclaration);

        var output = await RunAsync("Format", Document, codePage);

        AssertUtf8(expected, output);
    }

    [Theory]
    [InlineData(LegacyCodePage)]
    [InlineData(Utf8CodePage)]
    public async Task Minimize_keeps_non_ascii_characters(int codePage)
    {
        var expected = new Formatter().Minimize(Document, TestOptions.NoDeclaration);

        var output = await RunAsync("Minimize", Document, codePage);

        AssertUtf8(expected, output);
    }

    [Theory]
    [InlineData(LegacyCodePage)]
    [InlineData(Utf8CodePage)]
    public async Task Character_references_are_written_as_utf8(int codePage)
    {
        var output = await RunAsync("Format", "<r>&#252;&#160;x</r>", codePage);

        AssertUtf8("<r>\u00FC\u00A0x</r>", output);
    }

    [Theory]
    [InlineData(LegacyCodePage)]
    [InlineData(Utf8CodePage)]
    public async Task A_literal_nbsp_is_escaped_when_the_option_is_on(int codePage)
    {
        var output = await RunAsync("Format", "<r>a\u00A0b</r>", codePage, escapeInvisible: true);

        AssertUtf8("<r>a&#xA0;b</r>", output);
    }

    // Built by hand: JsonSerializer would write the non-ASCII characters as \u escapes, and stdin would be pure ASCII.
    private static Task<byte[]> RunAsync(string actionKind, string xml, int codePage, bool escapeInvisible = false) =>
        CommandLineProcess.RunAsync($$"""
                                      {
                                        "xml": "{{xml}}",
                                        "actionKind": "{{actionKind}}",
                                        "formattingOptions": {
                                          "addXmlDeclarationIfMissing": false,
                                          "escapeInvisibleNonAsciiCharacters": {{(escapeInvisible ? "true" : "false")}}
                                        }
                                      }
                                      """,
                                    codePage);

    // Hex, so a mismatch shows the bytes and an unexpected BOM is visible.
    private static void AssertUtf8(string expected, byte[] actual) =>
        Assert.Equal(Convert.ToHexString(Encoding.UTF8.GetBytes(expected)), Convert.ToHexString(actual));
}
