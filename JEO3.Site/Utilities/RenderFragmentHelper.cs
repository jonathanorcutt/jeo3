using JEO3.Site.Components.Icons;
using Microsoft.AspNetCore.Components;

namespace JEO3.Site
{
    internal static class RenderFragmentHelper
    {
        internal static RenderFragment GetVSIcon(string name, int width, int height, string cls = "")
        {
            return (__builder) =>
            {
                __builder.OpenComponent<VSIcon>(0);
                __builder.AddAttribute(1, "Width", width);
                __builder.AddAttribute(2, "Height", height);
                __builder.AddAttribute(3, "Name", name);
                __builder.AddAttribute(4, "Type", VSIconType.VSCode);
                __builder.AddAttribute(5, "Class", cls);
                __builder.CloseComponent();
            };
        }
    }
}
