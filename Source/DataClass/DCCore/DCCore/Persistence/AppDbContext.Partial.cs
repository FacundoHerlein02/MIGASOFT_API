using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace DCCore.Persistence.Generated;

public partial class AppDbContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        // SQL Server is the single authority on deletes.
        // No FK may cascade, be nulled out, or be severed in memory by EF:
        // removing a parent must fail with SqlException 547 instead of
        // silently touching or orphaning its children.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes().Cast<IMutableEntityType>())
        {
            foreach (var foreignKey in entityType.GetForeignKeys())
            {
                foreignKey.DeleteBehavior = DeleteBehavior.ClientNoAction;
            }
        }
    }
}
