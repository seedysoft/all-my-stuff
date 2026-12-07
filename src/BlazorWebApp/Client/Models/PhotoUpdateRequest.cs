namespace Seedysoft.BlazorWebApp.Client.Models;

public sealed record PhotoUpdateRequest(int Year, string FileName, List<string> Tags);
