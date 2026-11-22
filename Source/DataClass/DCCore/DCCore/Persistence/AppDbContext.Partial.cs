using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace DCCore.Persistence.Generated;

public partial class AppDbContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        // SQL Server es la única autoridad sobre los borrados.
        // Ninguna FK puede borrar en cascada, quedar en null ni cortarse en memoria por EF:
        // borrar un padre debe fallar con SqlException 547 en lugar de
        // tocar o dejar huérfanos a sus hijos en silencio.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes().Cast<IMutableEntityType>())
        {
            foreach (var foreignKey in entityType.GetForeignKeys())
            {
                foreignKey.DeleteBehavior = DeleteBehavior.ClientNoAction;
            }
        }
    }
}
