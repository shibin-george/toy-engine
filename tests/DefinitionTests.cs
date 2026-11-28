using LiveEngine;
using LiveEngine.Definitions;
using Xunit;

namespace LiveEngine.Tests;

public sealed class DefinitionTests
{
    [Fact]
    public void Loader_RejectsFlowToUnknownElement()
    {
        const string json = """
            { "name": "broken", "nodes": [
                { "id": "start", "kind": "start", "next": "nowhere" },
                { "id": "end", "kind": "end" } ] }
            """;

        var error = Assert.Throws<InvalidDataException>(() => ProcessLoader.Parse(json));

        Assert.Contains("nowhere", error.Message);
    }

    [Fact]
    public void Loader_GivesForEachBodyItsOwnScope()
    {
        const string json = """
            { "name": "loop", "nodes": [
                { "id": "start", "kind": "start", "next": "each" },
                { "id": "each", "kind": "forEach", "collection": "items", "item": "item", "next": "end",
                  "body": [ { "id": "s", "kind": "start", "next": "e" }, { "id": "e", "kind": "end" } ] },
                { "id": "end", "kind": "end" } ] }
            """;

        var definition = ProcessLoader.Parse(json);

        Assert.Equal("s", definition.Scope("each").Start.Id);
    }

    [Theory]
    [InlineData("decision == approve", true)]
    [InlineData("decision != approve", false)]
    [InlineData("days <= 30", true)]
    [InlineData("days > 30", false)]
    [InlineData("decision == approve && days > 30", false)]
    public void Conditions_AreEvaluatedAgainstVariables(string condition, bool expected)
    {
        var variables = new Dictionary<string, string> { ["decision"] = "approve", ["days"] = "10" };

        Assert.Equal(expected, Expressions.IsTrue(condition, variables));
    }

    [Fact]
    public void Templates_ReplacePlaceholders()
    {
        var variables = new Dictionary<string, string> { ["order"] = "A17" };

        Assert.Equal("Order A17 is paid.", Expressions.Render("Order ${order} is paid.", variables));
    }
}
