namespace Seedysoft.Libs.Infrastructure.Base.Extensions;

public static class DbContextOptionsBuilderExtensions
{
    extension(Microsoft.EntityFrameworkCore.DbContextOptionsBuilder dbContextOptionsBuilder)
    {
        public Microsoft.EntityFrameworkCore.DbContextOptionsBuilder ConfigureDebugOptions()
        {
            if (System.Diagnostics.Debugger.IsAttached)
            {
                dbContextOptionsBuilder = dbContextOptionsBuilder
                    .EnableDetailedErrors()
                    .EnableSensitiveDataLogging()
                    .LogTo(Console.WriteLine, Microsoft.Extensions.Logging.LogLevel.Debug);
            }

            return dbContextOptionsBuilder;
        }
    }
}
