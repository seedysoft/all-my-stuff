using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace Seedysoft.BlazorWebApp.Server.Components;

public partial class App
{
    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = default!;

    private IComponentRenderMode? PageRenderMode => HttpContext.AcceptsInteractiveRouting()
        ? Microsoft.AspNetCore.Components.Web.RenderMode.InteractiveAuto
        : null;
}
