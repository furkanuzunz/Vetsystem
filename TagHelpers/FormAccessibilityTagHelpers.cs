using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Vetsystem.TagHelpers;

// Model Binding alanlarını değiştirmeden Razor'ın hata/etiket ilişkisini tamamlar.
[HtmlTargetElement("input", Attributes = "asp-for")]
[HtmlTargetElement("select", Attributes = "asp-for")]
[HtmlTargetElement("textarea", Attributes = "asp-for")]
public sealed class FormFieldAccessibilityTagHelper : TagHelper
{
    [HtmlAttributeName("asp-for")]
    public ModelExpression For { get; set; } = null!;
    [ViewContext, HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;
    public override int Order => 2000;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var type = output.Attributes["type"]?.Value?.ToString();
        if (type is "hidden" or "checkbox" or "radio") return;
        var name = ViewContext.ViewData.TemplateInfo.GetFullHtmlFieldName(For.Name);
        var errorId = TagBuilder.CreateSanitizedId(name, "_") + "-hata";
        var describedBy = output.Attributes["aria-describedby"]?.Value?.ToString();
        output.Attributes.SetAttribute("aria-describedby",
            string.IsNullOrWhiteSpace(describedBy) ? errorId : describedBy + " " + errorId);
        if (For.Metadata.IsRequired) output.Attributes.SetAttribute("aria-required", "true");
        if (ViewContext.ViewData.ModelState.TryGetValue(name, out var state) && state.Errors.Count > 0)
            output.Attributes.SetAttribute("aria-invalid", "true");
    }
}

[HtmlTargetElement("span", Attributes = "asp-validation-for")]
public sealed class FormErrorAccessibilityTagHelper : TagHelper
{
    [HtmlAttributeName("asp-validation-for")]
    public ModelExpression For { get; set; } = null!;
    [ViewContext, HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;
    public override int Order => 2000;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        if (output.Attributes.ContainsName("id")) return;
        var name = ViewContext.ViewData.TemplateInfo.GetFullHtmlFieldName(For.Name);
        output.Attributes.SetAttribute("id", TagBuilder.CreateSanitizedId(name, "_") + "-hata");
    }
}

[HtmlTargetElement("label", Attributes = "asp-for")]
public sealed class RequiredLabelTagHelper : TagHelper
{
    [HtmlAttributeName("asp-for")]
    public ModelExpression For { get; set; } = null!;
    public override int Order => 2000;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        if (!For.Metadata.IsRequired || For.Metadata.ModelType == typeof(bool)) return;
        output.PostContent.AppendHtml("<span class=\"required-mark\" aria-hidden=\"true\"> *</span>" +
            "<span class=\"visually-hidden\"> (zorunlu)</span>");
    }
}
