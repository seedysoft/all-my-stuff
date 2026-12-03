namespace Seedysoft.Libs.Core.Extensions;

public static class StringExtensions
{
    private static readonly string[] HtmlStrings = ["<a", "</", "/>"];

    extension(string text)
    {
        public bool ContainsHtml() => HtmlStrings.Any(text.Contains);
    }
}
