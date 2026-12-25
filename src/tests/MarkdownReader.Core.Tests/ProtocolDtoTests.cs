using System.Text.Json;
using MarkdownReader.Core.Models.Protocol;
using Xunit;

namespace MarkdownReader.Core.Tests;

public sealed class ProtocolDtoTests
{
    private static readonly JsonSerializerOptions CamelCaseOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    [Fact]
    public void LoadDocumentMessage_DefaultPreserveScrollIsFalse()
    {
        var message = new LoadDocumentMessage("1", 5, null);
        Assert.False(message.PreserveScroll);
    }

    [Fact]
    public void LoadDocumentMessage_SerializesPreserveScrollInCamelCase()
    {
        var message = new LoadDocumentMessage("3", 12, null, PreserveScroll: true);
        var json = JsonSerializer.Serialize(message, CamelCaseOptions);
        using var doc = JsonDocument.Parse(json);
        Assert.Equal("3", doc.RootElement.GetProperty("docId").GetString());
        Assert.Equal(12, doc.RootElement.GetProperty("requestId").GetInt64());
        Assert.True(doc.RootElement.GetProperty("preserveScroll").GetBoolean());
    }

    [Fact]
    public void LoadDocumentMessage_RoundTripsThroughDeserialize()
    {
        var original = new LoadDocumentMessage("9", 42, "数学公式", PreserveScroll: true);
        var json = JsonSerializer.Serialize(original, CamelCaseOptions);
        var clone = JsonSerializer.Deserialize<LoadDocumentMessage>(json, CamelCaseOptions);
        Assert.NotNull(clone);
        Assert.Equal(original, clone);
    }
}
