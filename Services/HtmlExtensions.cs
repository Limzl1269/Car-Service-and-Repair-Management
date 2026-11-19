using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CarServiceAndRepairManagement.Services;

public static class HtmlExtensions
{
    // @Html.Icon("car") draws a symbol from the sprite in Views/Shared/_Icons.cshtml.
    public static IHtmlContent Icon(this IHtmlHelper html, string name, string css = "i") =>
        new HtmlString($"<svg class=\"{css}\" aria-hidden=\"true\"><use href=\"#i-{name}\"/></svg>");

    // The Redrawn Arrow from Effect Atlas: a spent copy and a fresh copy of the same arrow (see effect.css).
    private const string Strokes =
        "<path class=\"ra-stem\" pathLength=\"1\" d=\"M1 6H23\"/><path class=\"ra-hook\" pathLength=\"1\" d=\"M23 6L18 1.5\"/><path class=\"ra-hook\" pathLength=\"1\" d=\"M23 6L18 10.5\"/>";

    public static IHtmlContent Arrow(this IHtmlHelper html) => new HtmlString(
        $"<span class=\"cta-arrow\"><svg class=\"rd-arrow\" viewBox=\"0 0 24 12\" aria-hidden=\"true\"><g class=\"ra-spent\">{Strokes}</g><g class=\"ra-fresh\">{Strokes}</g></svg></span>");
}
