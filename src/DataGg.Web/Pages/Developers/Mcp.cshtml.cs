using DataGg.Web.Models;

namespace DataGg.Web.Pages.Developers;

/// <summary>How to connect an AI assistant to data.gg over the Model Context Protocol.</summary>
public class McpModel : BreadcrumPageModel
{
    public const string Url = Seo.Site + "/mcp";

    public McpModel()
    {
        Breadcrums.Add(new Breadcrum("Developers", "/Developers"));
        Breadcrums.Add(new Breadcrum("AI assistants", string.Empty));
    }

    public string ClaudeCode => $"claude mcp add --transport http datagg {Url}";

    public string Config => $$"""
        {
          "mcpServers": {
            "datagg": {
              "type": "http",
              "url": "{{Url}}"
            }
          }
        }
        """;
}
