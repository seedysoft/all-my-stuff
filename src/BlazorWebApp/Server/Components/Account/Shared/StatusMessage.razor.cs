using Microsoft.AspNetCore.Components;

namespace Seedysoft.BlazorWebApp.Server.Components.Account.Shared;

public partial class StatusMessage
{
    [Parameter]
    public string? Message { get; set; }
}
