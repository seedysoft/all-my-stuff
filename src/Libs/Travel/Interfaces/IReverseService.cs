
namespace Seedysoft.Libs.Travel.Interfaces;

public interface IReverseService
{
    Task<string[]> ReverseAsync(
        Core.Models.Location location,
        CancellationToken cancellationToken);
}
