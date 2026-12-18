using BlazorMonaco.Editor;
using JEO3.Core;

namespace JEO3.Site.Components
{
    public enum MonacoLanguageType
    {
        SQL,
        CSharp
    }
    internal static class MonacoHelpers
    {
        internal static StandaloneEditorConstructionOptions EditorOptions(StandaloneCodeEditor editor, MonacoLanguageType language, string defaultText = "", bool ascii = true)
        {
            var br = "\r\n";
            var text = ascii == false ? defaultText : string.Join(br, A5C11.GetAsciiArt(defaultText, true).Split('\n').Select(v => " " + v.Replace("\r", "").Replace(" ", " ")));
            return new StandaloneEditorConstructionOptions
            {
                AutomaticLayout = true,
                Value = text,
                Minimap = new EditorMinimapOptions { Enabled = false },
                FontSize = 14,
                FontFamily = "Consolas, Cascadia Mono, Cascadia Code, Courier New, monospace",
                Language = language == MonacoLanguageType.SQL ? "sql" : "csharp",
                Theme = "vs",
                //LineNumbers = "off",
                //RenderLineHighlight = "none",
                Guides = new GuidesOptions() { Indentation = false },
                MouseWheelZoom = true,
                CodeLens = false,
                SnippetSuggestions = "none",
                QuickSuggestions = new QuickSuggestionsOptions { Other = "false", Comments = "false", Strings = "false" },
                ScrollBeyondLastLine = false
            };
        }

        internal static MonacoThemeData GetTheme()
        {
            return new MonacoThemeData
            {
                Base = "vs-dark",
                Inherit = true,
                Colors = new Dictionary<string, string>
            {
                { "editor.background", "#000000" },
                { "editor.foreground", "#00FF00" },
                { "editorCursor.foreground", "#00FF00" },
                { "editor.lineHighlightBackground", "#000000" }
            },
                Rules = new List<MonacoTokenRule>
            {
            new MonacoTokenRule { Token = "", Foreground = "00FF00" }
            }
            };
        }
    }
}