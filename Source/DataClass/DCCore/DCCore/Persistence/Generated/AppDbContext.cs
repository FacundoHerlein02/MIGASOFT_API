using System;
using System.Collections.Generic;
using DCCore.Persistence.Generated.Entities;
using Microsoft.EntityFrameworkCore;

namespace DCCore.Persistence.Generated;

public partial class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AlicuotaIVA> AlicuotaIVA { get; set; }

    public virtual DbSet<Articulo> Articulo { get; set; }

    public virtual DbSet<ArticuloCodigo> ArticuloCodigo { get; set; }

    public virtual DbSet<ArticuloTipo> ArticuloTipo { get; set; }

    public virtual DbSet<CategoriaIVA> CategoriaIVA { get; set; }

    public virtual DbSet<Cliente> Cliente { get; set; }

    public virtual DbSet<ClienteEnvaseSaldo> ClienteEnvaseSaldo { get; set; }

    public virtual DbSet<ClienteListaPrecio> ClienteListaPrecio { get; set; }

    public virtual DbSet<Envase> Envase { get; set; }

    public virtual DbSet<EnvaseKardex> EnvaseKardex { get; set; }

    public virtual DbSet<EnvaseKardexTipoMov> EnvaseKardexTipoMov { get; set; }

    public virtual DbSet<EnvaseStock> EnvaseStock { get; set; }

    public virtual DbSet<ListaPrecio> ListaPrecio { get; set; }

    public virtual DbSet<ListaPrecioDetalle> ListaPrecioDetalle { get; set; }

    public virtual DbSet<Moneda> Moneda { get; set; }

    public virtual DbSet<Sucursal> Sucursal { get; set; }

    public virtual DbSet<UnidadMedida> UnidadMedida { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AlicuotaIVA>(entity =>
        {
            entity.HasIndex(e => e.Alicuota, "UX_AlicuotaIVA_Alicuota")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Alicuota).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_AlicuotaIVA_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);
        });

        modelBuilder.Entity<Articulo>(entity =>
        {
            entity.HasIndex(e => e.AlicuotaIVAId, "IX_Articulo_AlicuotaIVAId");

            entity.HasIndex(e => e.ArticuloTipoId, "IX_Articulo_ArticuloTipoId");

            entity.HasIndex(e => e.ArticuloMedidaId, "IX_Articulo_UnidadMedidaId");

            entity.HasIndex(e => e.Codigo, "UX_Articulo_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Codigo)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Articulo_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(120)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.AlicuotaIVA).WithMany(p => p.Articulo)
                .HasForeignKey(d => d.AlicuotaIVAId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Articulo_AlicuotaIVA");

            entity.HasOne(d => d.ArticuloMedida).WithMany(p => p.Articulo)
                .HasForeignKey(d => d.ArticuloMedidaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Articulo_UnidadMedida");

            entity.HasOne(d => d.ArticuloTipo).WithMany(p => p.Articulo)
                .HasForeignKey(d => d.ArticuloTipoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Articulo_ArticuloTipo");
        });

        modelBuilder.Entity<ArticuloCodigo>(entity =>
        {
            entity.HasIndex(e => e.ArticuloId, "IX_ArticuloCodigo_ArticuloId");

            entity.HasIndex(e => e.Codigo, "UX_ArticuloCodigo_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Codigo)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ArticuloCodigo_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.Articulo).WithMany(p => p.ArticuloCodigo)
                .HasForeignKey(d => d.ArticuloId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ArticuloCodigo_Articulo");
        });

        modelBuilder.Entity<ArticuloTipo>(entity =>
        {
            entity.HasIndex(e => e.Descripcion, "UX_ArticuloTipo_Descripcion")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ArticuloTipo_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);
        });

        modelBuilder.Entity<CategoriaIVA>(entity =>
        {
            entity.HasIndex(e => e.Codigo, "UX_CategoriaIVA_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.Descripcion, "UX_CategoriaIVA_Descripcion")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Codigo)
                .HasMaxLength(2)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_CategoriaIVA_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);
        });

        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.HasIndex(e => e.CategoriaIVAId, "IX_Cliente_CategoriaIVAId").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.CUIT, "UX_Cliente_CUIT")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.Codigo, "UX_Cliente_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_Cliente_Activo");
            entity.Property(e => e.CUIT)
                .HasMaxLength(11)
                .IsUnicode(false);
            entity.Property(e => e.Codigo)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Cliente_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.NombreFantasia)
                .HasMaxLength(150)
                .IsUnicode(false);
            entity.Property(e => e.Observaciones)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.RazonSocial)
                .HasMaxLength(150)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.CategoriaIVA).WithMany(p => p.Cliente)
                .HasForeignKey(d => d.CategoriaIVAId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Cliente_CategoriaIVA");
        });

        modelBuilder.Entity<ClienteEnvaseSaldo>(entity =>
        {
            entity.HasIndex(e => e.EnvaseId, "IX_ClienteEnvaseSaldo_EnvaseId");

            entity.HasIndex(e => new { e.ClienteId, e.EnvaseId }, "UQ_ClienteEnvaseSaldo_Cliente_Envase").IsUnique();

            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ClienteEnvaseSaldo_CreatedDate");
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.Cliente).WithMany(p => p.ClienteEnvaseSaldo)
                .HasForeignKey(d => d.ClienteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteEnvaseSaldo_Cliente");

            entity.HasOne(d => d.Envase).WithMany(p => p.ClienteEnvaseSaldo)
                .HasForeignKey(d => d.EnvaseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteEnvaseSaldo_Envase");
        });

        modelBuilder.Entity<ClienteListaPrecio>(entity =>
        {
            entity.HasIndex(e => e.ListaPrecioId, "IX_ClienteListaPrecio_ListaPrecioId");

            entity.HasIndex(e => new { e.ClienteId, e.ListaPrecioId }, "UX_ClienteListaPrecio_Cliente_Lista")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ClienteListaPrecio_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.Cliente).WithMany(p => p.ClienteListaPrecio)
                .HasForeignKey(d => d.ClienteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteListaPrecio_Cliente");

            entity.HasOne(d => d.ListaPrecio).WithMany(p => p.ClienteListaPrecio)
                .HasForeignKey(d => d.ListaPrecioId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteListaPrecio_ListaPrecio");
        });

        modelBuilder.Entity<Envase>(entity =>
        {
            entity.HasIndex(e => e.Codigo, "UX_Envase_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Codigo)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Envase_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);
        });

        modelBuilder.Entity<EnvaseKardex>(entity =>
        {
            entity.HasIndex(e => new { e.ClienteId, e.FechaMovimiento }, "IX_EnvaseKardex_ClienteId_FechaMovimiento").IsDescending(false, true);

            entity.HasIndex(e => new { e.EnvaseId, e.FechaMovimiento }, "IX_EnvaseKardex_EnvaseId_FechaMovimiento").IsDescending(false, true);

            entity.HasIndex(e => new { e.SucursalId, e.FechaMovimiento }, "IX_EnvaseKardex_SucursalId_FechaMovimiento").IsDescending(false, true);

            entity.HasIndex(e => e.TipoMovimientoId, "IX_EnvaseKardex_TipoMovimientoId");

            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_EnvaseKardex_CreatedDate");
            entity.Property(e => e.FechaMovimiento).HasPrecision(3);
            entity.Property(e => e.Observaciones)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.TipoMovimientoId)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();

            entity.HasOne(d => d.Cliente).WithMany(p => p.EnvaseKardex)
                .HasForeignKey(d => d.ClienteId)
                .HasConstraintName("FK_EnvaseKardex_Cliente");

            entity.HasOne(d => d.Envase).WithMany(p => p.EnvaseKardex)
                .HasForeignKey(d => d.EnvaseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_EnvaseKardex_Envase");

            entity.HasOne(d => d.Sucursal).WithMany(p => p.EnvaseKardex)
                .HasForeignKey(d => d.SucursalId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_EnvaseKardex_Sucursal");

            entity.HasOne(d => d.TipoMovimiento).WithMany(p => p.EnvaseKardex)
                .HasForeignKey(d => d.TipoMovimientoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_EnvaseKardex_TipoMov");
        });

        modelBuilder.Entity<EnvaseKardexTipoMov>(entity =>
        {
            entity.HasIndex(e => e.Descripcion, "UX_EnvaseKardexTipoMov_Descripcion")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Id)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_EnvaseKardexTipoMov_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Impacto)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);
        });

        modelBuilder.Entity<EnvaseStock>(entity =>
        {
            entity.HasIndex(e => e.EnvaseId, "IX_EnvaseStock_EnvaseId");

            entity.HasIndex(e => new { e.SucursalId, e.EnvaseId }, "UQ_EnvaseStock_Sucursal_Envase").IsUnique();

            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_EnvaseStock_CreatedDate");
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.Envase).WithMany(p => p.EnvaseStock)
                .HasForeignKey(d => d.EnvaseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_EnvaseStock_Envase");

            entity.HasOne(d => d.Sucursal).WithMany(p => p.EnvaseStock)
                .HasForeignKey(d => d.SucursalId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_EnvaseStock_Sucursal");
        });

        modelBuilder.Entity<ListaPrecio>(entity =>
        {
            entity.HasIndex(e => e.MonedaId, "IX_ListaPrecio_MonedaId");

            entity.HasIndex(e => e.Codigo, "UX_ListaPrecio_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Codigo)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ListaPrecio_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.Moneda).WithMany(p => p.ListaPrecio)
                .HasForeignKey(d => d.MonedaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ListaPrecio_Moneda");
        });

        modelBuilder.Entity<ListaPrecioDetalle>(entity =>
        {
            entity.HasIndex(e => e.ArticuloId, "IX_ListaPrecioDetalle_ArticuloId");

            entity.HasIndex(e => new { e.ListaPrecioId, e.ArticuloId }, "UX_ListaPrecioDetalle_Lista_Articulo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ListaPrecioDetalle_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Precio).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.Articulo).WithMany(p => p.ListaPrecioDetalle)
                .HasForeignKey(d => d.ArticuloId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ListaPrecioDetalle_Articulo");

            entity.HasOne(d => d.ListaPrecio).WithMany(p => p.ListaPrecioDetalle)
                .HasForeignKey(d => d.ListaPrecioId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ListaPrecioDetalle_ListaPrecio");
        });

        modelBuilder.Entity<Moneda>(entity =>
        {
            entity.HasIndex(e => e.Codigo, "UX_Moneda_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Codigo)
                .HasMaxLength(3)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Moneda_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);
        });

        modelBuilder.Entity<Sucursal>(entity =>
        {
            entity.HasIndex(e => e.Codigo, "UX_Sucursal_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.Descripcion, "UX_Sucursal_Descripcion")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Codigo)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Sucursal_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(150)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);
        });

        modelBuilder.Entity<UnidadMedida>(entity =>
        {
            entity.HasIndex(e => e.Simbolo, "UX_UnidadMedida_Simbolo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_UnidadMedida_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Simbolo)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
