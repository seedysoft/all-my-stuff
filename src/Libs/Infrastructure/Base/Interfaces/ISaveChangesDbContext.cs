namespace Seedysoft.Libs.Infrastructure.Base.Interfaces;

public interface ISaveChangesDbContext
{
    int SaveChanges();
    int SaveChanges(bool acceptAllChangesOnSuccess);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default);

    // Implementation (copy and remove comments):   
    //  public override int SaveChanges() => SaveChanges(true);
    //  public override int SaveChanges(bool acceptAllChangesOnSuccess)
    //  { 
    //      int Retries = 2;
    //      
    //      while (Retries > 0)
    //      {
    //          try
    //          {
    //              return base.SaveChanges(acceptAllChangesOnSuccess);
    //          }
    //          catch (DbUpdateException dbEx) when (dbEx.InnerException is Microsoft.Data.Sqlite.SqliteException se && se.SqliteErrorCode == 5)
    //          {
    //              Retries--;
    //          }
    //      }
    //      
    //      return base.SaveChanges(acceptAllChangesOnSuccess);
    //  }
    //  
    //  public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => SaveChangesAsync(true, cancellationToken);
    //  public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    //  {
    //      int Retries = 2;
    //      
    //      while (Retries > 0)
    //      {
    //          try
    //          {
    //              return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    //          }
    //          catch (DbUpdateException dbEx) when (dbEx.InnerException is Microsoft.Data.Sqlite.SqliteException se && se.SqliteErrorCode == 5)
    //          {
    //              Retries--;
    //          }
    //      }
    //      
    //      return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    //  }
}
