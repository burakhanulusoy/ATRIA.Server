using System.Text.Json.Nodes;

namespace ATRIA.Application.Features.Ai.Helpers;

// Yapay zekânın cevabının biçimi (JSON şeması). OpenAI'ın katı modu: bütün alanlar zorunlu, fazladan alan yasak.
public static class AiSchema
{
    public static JsonObject Text()
    {
        return new JsonObject { ["type"] = "string" };
    }

    public static JsonObject Integer()
    {
        return new JsonObject { ["type"] = "integer" };
    }

    public static JsonObject ListOf(JsonObject items)
    {
        return new JsonObject { ["type"] = "array", ["items"] = items };
    }

    public static JsonObject ObjectOf(params (string Name, JsonObject Schema)[] properties)
    {
        var required = new JsonArray();
        var schemas = new JsonObject();

        foreach ((string name, JsonObject schema) in properties)
        {
            required.Add(name);
            schemas[name] = schema;
        }

        return new JsonObject
        {
            ["type"] = "object",
            ["additionalProperties"] = false,
            ["required"] = required,
            ["properties"] = schemas
        };
    }
}