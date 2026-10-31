using DCCore.Models;
using Microsoft.EntityFrameworkCore;
namespace DCCore
{
    public class AppDbContext : DbContext
    {        
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) {   }

        //Tablas de la base de datos
        public DbSet<ArticuloModel> Articulos { get; set; }
        public DbSet<ClienteEnvaseSaldoModel> ClientesEnvasesSaldos { get; set; }
        public DbSet<ClienteModel> Clientes { get; set; }
        public DbSet<EnvaseModel> Envases { get; set; }
        public DbSet<EnvaseStockModel> EnvasesStock { get; set; }
        public DbSet<EnvaseKardexModel> EnvasesKardex { get; set; }
        public DbSet<EnvaseKardexTipoMovModel> EnvasesKardexTiposMovs {  get; set; }         
        public DbSet<SucursalModel> Sucursales { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            //Paso las tablas al nombre singular de la BD
            modelBuilder.Entity<ArticuloModel>()
                .ToTable("Articulo");

            modelBuilder.Entity<ClienteEnvaseSaldoModel>()
               .ToTable("ClienteEnvaseSaldo");

            modelBuilder.Entity<ClienteModel>()
                .ToTable("Cliente");

            modelBuilder.Entity<EnvaseModel>()
                .ToTable("Envase");

            modelBuilder.Entity<EnvaseStockModel>()
                .ToTable("EnvaseStock");
                
            modelBuilder.Entity<EnvaseKardexModel>()
                .ToTable("EnvaseKardex");

            modelBuilder.Entity<EnvaseKardexTipoMovModel>()
                .ToTable("EnvaseKardexTipoMov");           

            modelBuilder.Entity<SucursalModel>()
                .ToTable("Sucursal");         
        }
    }
}
