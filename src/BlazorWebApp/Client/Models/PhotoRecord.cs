namespace Seedysoft.BlazorWebApp.Client.Models;

public sealed record PhotoRecord(long PhotoId, int Year, string FileName, List<string> Tags, bool HasLocation);
