using System.Text.Json;
using System.Text.Json.Nodes;

namespace FinanceApp.Host.Desktop;

internal static class StatementFileAttach
{
    public static string WithOriginal(string payloadPath, string parsedJson)
    {
        if (string.IsNullOrWhiteSpace(payloadPath) || !File.Exists(payloadPath))
        {
            return parsedJson;
        }

        JsonNode? node;
        try
        {
            node = JsonNode.Parse(parsedJson);
        }
        catch (JsonException)
        {
            return parsedJson;
        }

        if (node is not JsonObject body)
        {
            return parsedJson;
        }

        var bytes = File.ReadAllBytes(payloadPath);
        body["fileName"] = Path.GetFileName(payloadPath);
        body["contentType"] = ContentType(payloadPath);
        body["contentBase64"] = Convert.ToBase64String(bytes);
        return body.ToJsonString();
    }

    private static string ContentType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".pdf" => "application/pdf",
        ".csv" => "text/csv",
        ".txt" => "text/plain",
        _ => "application/octet-stream"
    };
}
