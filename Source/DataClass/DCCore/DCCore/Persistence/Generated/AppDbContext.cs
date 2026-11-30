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

    public virtual DbSet<Banco> Banco { get; set; }

    public virtual DbSet<CategoriaIVA> CategoriaIVA { get; set; }

    public virtual DbSet<Cheque> Cheque { get; set; }

    public virtual DbSet<ChequeKardex> ChequeKardex { get; set; }

    public virtual DbSet<ChequeKardexTipoMov> ChequeKardexTipoMov { get; set; }

    public virtual DbSet<Cliente> Cliente { get; set; }

    public virtual DbSet<ClienteContacto> ClienteContacto { get; set; }

    public virtual DbSet<ClienteCuentaCorriente> ClienteCuentaCorriente { get; set; }

    public virtual DbSet<ClienteCuentaCorrienteAutorizado> ClienteCuentaCorrienteAutorizado { get; set; }

    public virtual DbSet<ClienteDireccion> ClienteDireccion { get; set; }

    public virtual DbSet<ClienteEnvaseSaldo> ClienteEnvaseSaldo { get; set; }

    public virtual DbSet<ClienteListaPrecio> ClienteListaPrecio { get; set; }

    public virtual DbSet<Comprobante> Comprobante { get; set; }

    public virtual DbSet<ComprobanteCAE> ComprobanteCAE { get; set; }

    public virtual DbSet<ComprobanteDetalle> ComprobanteDetalle { get; set; }

    public virtual DbSet<ComprobanteMedioPago> ComprobanteMedioPago { get; set; }

    public virtual DbSet<ComprobanteVencimiento> ComprobanteVencimiento { get; set; }

    public virtual DbSet<CondicionVenta> CondicionVenta { get; set; }

    public virtual DbSet<Envase> Envase { get; set; }

    public virtual DbSet<EnvaseKardex> EnvaseKardex { get; set; }

    public virtual DbSet<EnvaseKardexTipoMov> EnvaseKardexTipoMov { get; set; }

    public virtual DbSet<EnvaseStock> EnvaseStock { get; set; }

    public virtual DbSet<Imputacion> Imputacion { get; set; }

    public virtual DbSet<ListaPrecio> ListaPrecio { get; set; }

    public virtual DbSet<ListaPrecioDetalle> ListaPrecioDetalle { get; set; }

    public virtual DbSet<Localidad> Localidad { get; set; }

    public virtual DbSet<MarcaTarjeta> MarcaTarjeta { get; set; }

    public virtual DbSet<Moneda> Moneda { get; set; }

    public virtual DbSet<PlanFinanciacion> PlanFinanciacion { get; set; }

    public virtual DbSet<Provincia> Provincia { get; set; }

    public virtual DbSet<SecuenciaNumerica> SecuenciaNumerica { get; set; }

    public virtual DbSet<SecuenciaObjeto> SecuenciaObjeto { get; set; }

    public virtual DbSet<Sucursal> Sucursal { get; set; }

    public virtual DbSet<TasaMora> TasaMora { get; set; }

    public virtual DbSet<TipoComprobante> TipoComprobante { get; set; }

    public virtual DbSet<TipoComprobanteGrupo> TipoComprobanteGrupo { get; set; }

    public virtual DbSet<TipoContacto> TipoContacto { get; set; }

    public virtual DbSet<TipoDireccion> TipoDireccion { get; set; }

    public virtual DbSet<TipoMedioPago> TipoMedioPago { get; set; }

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
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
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

        modelBuilder.Entity<Banco>(entity =>
        {
            entity.HasIndex(e => e.CodigoBCRA, "UX_Banco_CodigoBCRA")
                .IsUnique()
                .HasFilter("([CodigoBCRA] IS NOT NULL AND [IsDeleted]=(0))");

            entity.HasIndex(e => e.Descripcion, "UX_Banco_Descripcion")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_Banco_Activo");
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Banco_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(80)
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

        modelBuilder.Entity<Cheque>(entity =>
        {
            entity.HasIndex(e => e.FechaPago, "IX_Cheque_FechaPago");

            entity.HasIndex(e => new { e.BancoId, e.Numero, e.CUITEmisor }, "UX_Cheque_Banco_Numero_Emisor").IsUnique();

            entity.Property(e => e.CUITEmisor)
                .HasMaxLength(11)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Cheque_CreatedDate");
            entity.Property(e => e.EmisorNombre)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.Importe).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Numero)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.Observaciones)
                .HasMaxLength(200)
                .IsUnicode(false);
            entity.Property(e => e.SucursalBanco)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.Tipo)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.Banco).WithMany(p => p.Cheque)
                .HasForeignKey(d => d.BancoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Cheque_Banco");

            entity.HasOne(d => d.Moneda).WithMany(p => p.Cheque)
                .HasForeignKey(d => d.MonedaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Cheque_Moneda");
        });

        modelBuilder.Entity<ChequeKardex>(entity =>
        {
            entity.HasIndex(e => e.BancoId, "IX_ChequeKardex_BancoId").HasFilter("([BancoId] IS NOT NULL)");

            entity.HasIndex(e => e.ChequeId, "IX_ChequeKardex_ChequeId");

            entity.HasIndex(e => e.ClienteId, "IX_ChequeKardex_ClienteId").HasFilter("([ClienteId] IS NOT NULL)");

            entity.HasIndex(e => e.ComprobanteMedioPagoId, "IX_ChequeKardex_ComprobanteMedioPagoId").HasFilter("([ComprobanteMedioPagoId] IS NOT NULL)");

            entity.HasIndex(e => e.ChequeId, "UX_ChequeKardex_Ingreso")
                .IsUnique()
                .HasFilter("([ChequeKardexTipoMovId]='I')");

            entity.Property(e => e.ChequeKardexTipoMovId)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ChequeKardex_CreatedDate");
            entity.Property(e => e.Observaciones)
                .HasMaxLength(200)
                .IsUnicode(false);

            entity.HasOne(d => d.Banco).WithMany(p => p.ChequeKardex)
                .HasForeignKey(d => d.BancoId)
                .HasConstraintName("FK_ChequeKardex_Banco");

            entity.HasOne(d => d.Cheque).WithOne(p => p.ChequeKardex)
                .HasForeignKey<ChequeKardex>(d => d.ChequeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ChequeKardex_Cheque");

            entity.HasOne(d => d.ChequeKardexTipoMov).WithMany(p => p.ChequeKardex)
                .HasForeignKey(d => d.ChequeKardexTipoMovId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ChequeKardex_TipoMov");

            entity.HasOne(d => d.Cliente).WithMany(p => p.ChequeKardex)
                .HasForeignKey(d => d.ClienteId)
                .HasConstraintName("FK_ChequeKardex_Cliente");

            entity.HasOne(d => d.ComprobanteMedioPago).WithMany(p => p.ChequeKardex)
                .HasForeignKey(d => d.ComprobanteMedioPagoId)
                .HasConstraintName("FK_ChequeKardex_ComprobanteMedioPago");
        });

        modelBuilder.Entity<ChequeKardexTipoMov>(entity =>
        {
            entity.HasIndex(e => e.Descripcion, "UX_ChequeKardexTipoMov_Descripcion")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Id)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ChequeKardexTipoMov_CreatedDate");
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
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.CategoriaIVA).WithMany(p => p.Cliente)
                .HasForeignKey(d => d.CategoriaIVAId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Cliente_CategoriaIVA");
        });

        modelBuilder.Entity<ClienteContacto>(entity =>
        {
            entity.HasIndex(e => e.ClienteId, "IX_ClienteContacto_ClienteId").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.TipoContactoId, "IX_ClienteContacto_TipoContactoId");

            entity.HasIndex(e => e.ValorNormalizado, "IX_ClienteContacto_ValorNormalizado").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => new { e.ClienteId, e.TipoContactoId }, "UX_ClienteContacto_Principal")
                .IsUnique()
                .HasFilter("([EsPrincipal]=(1) AND [IsDeleted]=(0))");

            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ClienteContacto_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);
            entity.Property(e => e.Valor)
                .HasMaxLength(200)
                .IsUnicode(false);
            entity.Property(e => e.ValorNormalizado)
                .HasMaxLength(200)
                .IsUnicode(false);

            entity.HasOne(d => d.Cliente).WithMany(p => p.ClienteContacto)
                .HasForeignKey(d => d.ClienteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteContacto_Cliente");

            entity.HasOne(d => d.TipoContacto).WithMany(p => p.ClienteContacto)
                .HasForeignKey(d => d.TipoContactoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteContacto_TipoContacto");
        });

        modelBuilder.Entity<ClienteCuentaCorriente>(entity =>
        {
            entity.HasIndex(e => e.MonedaId, "IX_ClienteCuentaCorriente_MonedaId");

            entity.HasIndex(e => new { e.ClienteId, e.MonedaId }, "UX_ClienteCuentaCorriente_Cliente_Moneda")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_ClienteCuentaCorriente_Activo");
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ClienteCuentaCorriente_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.LimiteCredito).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Observaciones)
                .HasMaxLength(200)
                .IsUnicode(false);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.Cliente).WithMany(p => p.ClienteCuentaCorriente)
                .HasForeignKey(d => d.ClienteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteCuentaCorriente_Cliente");

            entity.HasOne(d => d.Moneda).WithMany(p => p.ClienteCuentaCorriente)
                .HasForeignKey(d => d.MonedaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteCuentaCorriente_Moneda");
        });

        modelBuilder.Entity<ClienteCuentaCorrienteAutorizado>(entity =>
        {
            entity.HasIndex(e => e.ClienteId, "IX_ClienteCuentaCorrienteAutorizado_ClienteId");

            entity.HasIndex(e => new { e.ClienteCuentaCorrienteId, e.ClienteId }, "UX_ClienteCuentaCorrienteAutorizado_Cuenta_Cliente")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_ClienteCuentaCorrienteAutorizado_Activo");
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ClienteCuentaCorrienteAutorizado_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Observaciones)
                .HasMaxLength(200)
                .IsUnicode(false);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.ClienteCuentaCorriente).WithMany(p => p.ClienteCuentaCorrienteAutorizado)
                .HasForeignKey(d => d.ClienteCuentaCorrienteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteCuentaCorrienteAutorizado_Cuenta");

            entity.HasOne(d => d.Cliente).WithMany(p => p.ClienteCuentaCorrienteAutorizado)
                .HasForeignKey(d => d.ClienteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteCuentaCorrienteAutorizado_Cliente");
        });

        modelBuilder.Entity<ClienteDireccion>(entity =>
        {
            entity.HasIndex(e => e.ClienteId, "IX_ClienteDireccion_ClienteId").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.LocalidadId, "IX_ClienteDireccion_LocalidadId").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.TipoDireccionId, "IX_ClienteDireccion_TipoDireccionId");

            entity.HasIndex(e => new { e.ClienteId, e.EsPrincipal }, "UX_ClienteDireccion_Principal")
                .IsUnique()
                .HasFilter("([EsPrincipal]=(1) AND [IsDeleted]=(0))");

            entity.Property(e => e.Calle)
                .HasMaxLength(120)
                .IsUnicode(false);
            entity.Property(e => e.CodigoPostal)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ClienteDireccion_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Depto)
                .HasMaxLength(5)
                .IsUnicode(false);
            entity.Property(e => e.Manzana)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.Numero)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.Observaciones)
                .HasMaxLength(200)
                .IsUnicode(false);
            entity.Property(e => e.Piso)
                .HasMaxLength(5)
                .IsUnicode(false);
            entity.Property(e => e.Sector)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.Torre)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.Cliente).WithMany(p => p.ClienteDireccion)
                .HasForeignKey(d => d.ClienteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteDireccion_Cliente");

            entity.HasOne(d => d.Localidad).WithMany(p => p.ClienteDireccion)
                .HasForeignKey(d => d.LocalidadId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteDireccion_Localidad");

            entity.HasOne(d => d.TipoDireccion).WithMany(p => p.ClienteDireccion)
                .HasForeignKey(d => d.TipoDireccionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteDireccion_TipoDireccion");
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

        modelBuilder.Entity<Comprobante>(entity =>
        {
            entity.HasIndex(e => new { e.ClienteCuentaCorrienteId, e.Fecha }, "IX_Comprobante_ClienteCuentaCorriente_Fecha").HasFilter("([ClienteCuentaCorrienteId] IS NOT NULL)");

            entity.HasIndex(e => new { e.ClienteId, e.Fecha }, "IX_Comprobante_Cliente_Fecha");

            entity.HasIndex(e => e.ComprobanteOrigenId, "IX_Comprobante_ComprobanteOrigenId").HasFilter("([ComprobanteOrigenId] IS NOT NULL)");

            entity.HasIndex(e => e.Fecha, "IX_Comprobante_Fecha");

            entity.HasIndex(e => new { e.Prefijo, e.Numero }, "IX_Comprobante_Prefijo_Numero").HasFilter("([Prefijo] IS NOT NULL)");

            entity.HasIndex(e => new { e.PuntoVenta, e.Numero }, "IX_Comprobante_PuntoVenta_Numero").HasFilter("([PuntoVenta] IS NOT NULL)");

            entity.HasIndex(e => new { e.SucursalId, e.Fecha }, "IX_Comprobante_Sucursal_Fecha");

            entity.HasIndex(e => new { e.TipoComprobanteId, e.Fecha }, "IX_Comprobante_TipoComprobante_Fecha");

            entity.HasIndex(e => new { e.SecuenciaNumericaId, e.Numero }, "UX_Comprobante_Serie_Numero").IsUnique();

            entity.Property(e => e.AfectaStock).HasDefaultValue(true, "DF_Comprobante_AfectaStock");
            entity.Property(e => e.AnuladoDateUtc).HasPrecision(3);
            entity.Property(e => e.CAE)
                .HasMaxLength(14)
                .IsUnicode(false);
            entity.Property(e => e.CantidadCuotas).HasDefaultValue((short)1, "DF_Comprobante_CantidadCuotas");
            entity.Property(e => e.Cotizacion)
                .HasDefaultValue(1m, "DF_Comprobante_Cotizacion")
                .HasColumnType("decimal(18, 6)");
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Comprobante_CreatedDate");
            entity.Property(e => e.Descuento).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.IVA).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.MotivoAnulacion)
                .HasMaxLength(200)
                .IsUnicode(false);
            entity.Property(e => e.Observaciones)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.PercepcionIIBB).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Prefijo)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.ReceptorDocNro)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.ReceptorNombre)
                .HasMaxLength(150)
                .IsUnicode(false);
            entity.Property(e => e.SubTotal).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.TipoAutorizacion)
                .HasMaxLength(4)
                .IsUnicode(false);
            entity.Property(e => e.Total).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.ClienteCuentaCorriente).WithMany(p => p.Comprobante)
                .HasForeignKey(d => d.ClienteCuentaCorrienteId)
                .HasConstraintName("FK_Comprobante_ClienteCuentaCorriente");

            entity.HasOne(d => d.Cliente).WithMany(p => p.Comprobante)
                .HasForeignKey(d => d.ClienteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Comprobante_Cliente");

            entity.HasOne(d => d.ComprobanteOrigen).WithMany(p => p.InverseComprobanteOrigen)
                .HasForeignKey(d => d.ComprobanteOrigenId)
                .HasConstraintName("FK_Comprobante_ComprobanteOrigen");

            entity.HasOne(d => d.CondicionVenta).WithMany(p => p.Comprobante)
                .HasForeignKey(d => d.CondicionVentaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Comprobante_CondicionVenta");

            entity.HasOne(d => d.Moneda).WithMany(p => p.Comprobante)
                .HasForeignKey(d => d.MonedaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Comprobante_Moneda");

            entity.HasOne(d => d.PlanFinanciacion).WithMany(p => p.Comprobante)
                .HasForeignKey(d => d.PlanFinanciacionId)
                .HasConstraintName("FK_Comprobante_PlanFinanciacion");

            entity.HasOne(d => d.SecuenciaNumerica).WithMany(p => p.Comprobante)
                .HasForeignKey(d => d.SecuenciaNumericaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Comprobante_SecuenciaNumerica");

            entity.HasOne(d => d.Sucursal).WithMany(p => p.Comprobante)
                .HasForeignKey(d => d.SucursalId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Comprobante_Sucursal");

            entity.HasOne(d => d.TipoComprobante).WithMany(p => p.Comprobante)
                .HasForeignKey(d => d.TipoComprobanteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Comprobante_TipoComprobante");
        });

        modelBuilder.Entity<ComprobanteCAE>(entity =>
        {
            entity.HasIndex(e => e.CAE, "IX_ComprobanteCAE_CAE").HasFilter("([CAE] IS NOT NULL)");

            entity.HasIndex(e => e.ComprobanteId, "IX_ComprobanteCAE_ComprobanteId");

            entity.HasIndex(e => e.ComprobanteId, "UX_ComprobanteCAE_Comprobante_Aprobado")
                .IsUnique()
                .HasFilter("([Aprobado]=(1))");

            entity.Property(e => e.CAE)
                .HasMaxLength(14)
                .IsUnicode(false);
            entity.Property(e => e.CodigoResultado)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ComprobanteCAE_CreatedDate");
            entity.Property(e => e.Observaciones)
                .HasMaxLength(1000)
                .IsUnicode(false);
            entity.Property(e => e.TipoAutorizacion)
                .HasMaxLength(4)
                .IsUnicode(false);

            entity.HasOne(d => d.Comprobante).WithOne(p => p.ComprobanteCAE)
                .HasForeignKey<ComprobanteCAE>(d => d.ComprobanteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ComprobanteCAE_Comprobante");
        });

        modelBuilder.Entity<ComprobanteDetalle>(entity =>
        {
            entity.HasIndex(e => e.ArticuloId, "IX_ComprobanteDetalle_ArticuloId");

            entity.HasIndex(e => new { e.ComprobanteId, e.Orden }, "UX_ComprobanteDetalle_Comprobante_Orden").IsUnique();

            entity.Property(e => e.AlicuotaIVA).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.Cantidad).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ComprobanteDetalle_CreatedDate");
            entity.Property(e => e.Descripcion)
                .HasMaxLength(200)
                .IsUnicode(false);
            entity.Property(e => e.Descuento).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.IVA).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Neto).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.PrecioUnitario).HasColumnType("decimal(18, 4)");

            entity.HasOne(d => d.AlicuotaIVANavigation).WithMany(p => p.ComprobanteDetalle)
                .HasForeignKey(d => d.AlicuotaIVAId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ComprobanteDetalle_AlicuotaIVA");

            entity.HasOne(d => d.Articulo).WithMany(p => p.ComprobanteDetalle)
                .HasForeignKey(d => d.ArticuloId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ComprobanteDetalle_Articulo");

            entity.HasOne(d => d.Comprobante).WithMany(p => p.ComprobanteDetalle)
                .HasForeignKey(d => d.ComprobanteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ComprobanteDetalle_Comprobante");
        });

        modelBuilder.Entity<ComprobanteMedioPago>(entity =>
        {
            entity.HasIndex(e => e.ComprobanteId, "IX_ComprobanteMedioPago_ComprobanteId");

            entity.HasIndex(e => e.TipoMedioPagoId, "IX_ComprobanteMedioPago_TipoMedioPagoId");

            entity.HasIndex(e => e.ChequeId, "UX_ComprobanteMedioPago_ChequeId")
                .IsUnique()
                .HasFilter("([ChequeId] IS NOT NULL)");

            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ComprobanteMedioPago_CreatedDate");
            entity.Property(e => e.Importe).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.NumeroReferencia)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Observaciones)
                .HasMaxLength(200)
                .IsUnicode(false);

            entity.HasOne(d => d.Cheque).WithOne(p => p.ComprobanteMedioPago)
                .HasForeignKey<ComprobanteMedioPago>(d => d.ChequeId)
                .HasConstraintName("FK_ComprobanteMedioPago_Cheque");

            entity.HasOne(d => d.Comprobante).WithMany(p => p.ComprobanteMedioPago)
                .HasForeignKey(d => d.ComprobanteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ComprobanteMedioPago_Comprobante");

            entity.HasOne(d => d.MarcaTarjeta).WithMany(p => p.ComprobanteMedioPago)
                .HasForeignKey(d => d.MarcaTarjetaId)
                .HasConstraintName("FK_ComprobanteMedioPago_MarcaTarjeta");

            entity.HasOne(d => d.PlanFinanciacion).WithMany(p => p.ComprobanteMedioPago)
                .HasForeignKey(d => d.PlanFinanciacionId)
                .HasConstraintName("FK_ComprobanteMedioPago_PlanFinanciacion");

            entity.HasOne(d => d.TipoMedioPago).WithMany(p => p.ComprobanteMedioPago)
                .HasForeignKey(d => d.TipoMedioPagoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ComprobanteMedioPago_TipoMedioPago");
        });

        modelBuilder.Entity<ComprobanteVencimiento>(entity =>
        {
            entity.HasIndex(e => e.FechaVencimiento, "IX_ComprobanteVencimiento_FechaVencimiento");

            entity.HasIndex(e => new { e.ComprobanteId, e.NumeroCuota }, "UX_ComprobanteVencimiento_Comprobante_Cuota").IsUnique();

            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ComprobanteVencimiento_CreatedDate");
            entity.Property(e => e.Importe).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Comprobante).WithMany(p => p.ComprobanteVencimiento)
                .HasForeignKey(d => d.ComprobanteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ComprobanteVencimiento_Comprobante");
        });

        modelBuilder.Entity<CondicionVenta>(entity =>
        {
            entity.HasIndex(e => e.Descripcion, "UX_CondicionVenta_Descripcion")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_CondicionVenta_Activo");
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_CondicionVenta_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);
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
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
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

        modelBuilder.Entity<Imputacion>(entity =>
        {
            entity.HasIndex(e => e.ComprobanteOrigenId, "IX_Imputacion_ComprobanteOrigenId").HasFilter("([Anulado]=(0))");

            entity.HasIndex(e => new { e.ComprobanteVencimientoId, e.ComprobanteOrigenId }, "UX_Imputacion_Cuota")
                .IsUnique()
                .HasFilter("([Anulado]=(0))");

            entity.Property(e => e.AnuladoDateUtc).HasPrecision(3);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Imputacion_CreatedDate");
            entity.Property(e => e.Importe).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.MotivoAnulacion)
                .HasMaxLength(200)
                .IsUnicode(false);
            entity.Property(e => e.Observaciones)
                .HasMaxLength(200)
                .IsUnicode(false);

            entity.HasOne(d => d.ComprobanteOrigen).WithMany(p => p.Imputacion)
                .HasForeignKey(d => d.ComprobanteOrigenId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Imputacion_ComprobanteOrigen");

            entity.HasOne(d => d.ComprobanteVencimiento).WithMany(p => p.Imputacion)
                .HasForeignKey(d => d.ComprobanteVencimientoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Imputacion_ComprobanteVencimiento");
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
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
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
            entity.Property(e => e.Precio).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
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

        modelBuilder.Entity<Localidad>(entity =>
        {
            entity.HasIndex(e => new { e.ProvinciaId, e.Nombre }, "UX_Localidad_Provincia_Nombre")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_Localidad_Activo");
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Localidad_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Nombre)
                .HasMaxLength(80)
                .IsUnicode(false)
                .UseCollation("Modern_Spanish_CI_AI");
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.Provincia).WithMany(p => p.Localidad)
                .HasForeignKey(d => d.ProvinciaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Localidad_Provincia");
        });

        modelBuilder.Entity<MarcaTarjeta>(entity =>
        {
            entity.HasIndex(e => e.Descripcion, "UX_MarcaTarjeta_Descripcion")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_MarcaTarjeta_Activo");
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_MarcaTarjeta_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);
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

        modelBuilder.Entity<PlanFinanciacion>(entity =>
        {
            entity.HasIndex(e => e.MarcaTarjetaId, "IX_PlanFinanciacion_MarcaTarjetaId").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.CantidadCuotas, "UX_PlanFinanciacion_CuentaCorriente")
                .IsUnique()
                .HasFilter("([MarcaTarjetaId] IS NULL AND [IsDeleted]=(0))");

            entity.HasIndex(e => e.Descripcion, "UX_PlanFinanciacion_Descripcion")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_PlanFinanciacion_Activo");
            entity.Property(e => e.Coeficiente)
                .HasDefaultValue(1m, "DF_PlanFinanciacion_Coeficiente")
                .HasColumnType("decimal(9, 6)");
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_PlanFinanciacion_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(80)
                .IsUnicode(false);
            entity.Property(e => e.MesesEntreVencimientos).HasDefaultValue((short)1, "DF_PlanFinanciacion_MesesEntreVencimientos");
            entity.Property(e => e.MesesPrimerVencimiento).HasDefaultValue((short)1, "DF_PlanFinanciacion_MesesPrimerVencimiento");
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.MarcaTarjeta).WithMany(p => p.PlanFinanciacion)
                .HasForeignKey(d => d.MarcaTarjetaId)
                .HasConstraintName("FK_PlanFinanciacion_MarcaTarjeta");
        });

        modelBuilder.Entity<Provincia>(entity =>
        {
            entity.HasIndex(e => e.Codigo, "UX_Provincia_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.Nombre, "UX_Provincia_Nombre")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_Provincia_Activo");
            entity.Property(e => e.Codigo)
                .HasMaxLength(2)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Provincia_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Nombre)
                .HasMaxLength(50)
                .IsUnicode(false)
                .UseCollation("Modern_Spanish_CI_AI");
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);
        });

        modelBuilder.Entity<SecuenciaNumerica>(entity =>
        {
            entity.HasIndex(e => new { e.ObjetoId, e.SucursalId, e.Anio, e.TipoComprobanteId, e.PuntoVenta, e.Prefijo }, "UX_SecuenciaNumerica_Serie")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_SecuenciaNumerica_Activo");
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_SecuenciaNumerica_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Prefijo)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.Objeto).WithMany(p => p.SecuenciaNumerica)
                .HasForeignKey(d => d.ObjetoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SecuenciaNumerica_Objeto");

            entity.HasOne(d => d.Sucursal).WithMany(p => p.SecuenciaNumerica)
                .HasForeignKey(d => d.SucursalId)
                .HasConstraintName("FK_SecuenciaNumerica_Sucursal");

            entity.HasOne(d => d.TipoComprobante).WithMany(p => p.SecuenciaNumerica)
                .HasForeignKey(d => d.TipoComprobanteId)
                .HasConstraintName("FK_SecuenciaNumerica_TipoComprobante");
        });

        modelBuilder.Entity<SecuenciaObjeto>(entity =>
        {
            entity.HasIndex(e => e.Codigo, "UX_SecuenciaObjeto_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.Descripcion, "UX_SecuenciaObjeto_Descripcion")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_SecuenciaObjeto_Activo");
            entity.Property(e => e.Codigo)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_SecuenciaObjeto_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(80)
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

        modelBuilder.Entity<TasaMora>(entity =>
        {
            entity.HasIndex(e => e.FechaVigenciaDesde, "UX_TasaMora_FechaVigenciaDesde")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_TasaMora_Activo");
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_TasaMora_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.DiasBase).HasDefaultValue((short)30, "DF_TasaMora_DiasBase");
            entity.Property(e => e.TasaMensual).HasColumnType("decimal(9, 6)");
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);
        });

        modelBuilder.Entity<TipoComprobante>(entity =>
        {
            entity.HasIndex(e => e.TipoComprobanteGrupoId, "IX_TipoComprobante_GrupoId");

            entity.HasIndex(e => e.Codigo, "UX_TipoComprobante_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.CodigoARCA, "UX_TipoComprobante_CodigoARCA")
                .IsUnique()
                .HasFilter("([CodigoARCA] IS NOT NULL AND [IsDeleted]=(0))");

            entity.HasIndex(e => e.Descripcion, "UX_TipoComprobante_Descripcion")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Abreviatura)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_TipoComprobante_Activo");
            entity.Property(e => e.Codigo)
                .HasMaxLength(6)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_TipoComprobante_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(80)
                .IsUnicode(false);
            entity.Property(e => e.ImpactoStock)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.Letra)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.Signo)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.TipoComprobanteGrupo).WithMany(p => p.TipoComprobante)
                .HasForeignKey(d => d.TipoComprobanteGrupoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TipoComprobante_Grupo");
        });

        modelBuilder.Entity<TipoComprobanteGrupo>(entity =>
        {
            entity.HasIndex(e => e.Codigo, "UX_TipoComprobanteGrupo_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.Descripcion, "UX_TipoComprobanteGrupo_Descripcion")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_TipoComprobanteGrupo_Activo");
            entity.Property(e => e.Codigo)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_TipoComprobanteGrupo_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);
        });

        modelBuilder.Entity<TipoContacto>(entity =>
        {
            entity.HasIndex(e => e.Descripcion, "UX_TipoContacto_Descripcion")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_TipoContacto_Activo");
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_TipoContacto_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Formato)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);
        });

        modelBuilder.Entity<TipoDireccion>(entity =>
        {
            entity.HasIndex(e => e.Descripcion, "UX_TipoDireccion_Descripcion")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_TipoDireccion_Activo");
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_TipoDireccion_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);
        });

        modelBuilder.Entity<TipoMedioPago>(entity =>
        {
            entity.HasIndex(e => e.Codigo, "UX_TipoMedioPago_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.Descripcion, "UX_TipoMedioPago_Descripcion")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_TipoMedioPago_Activo");
            entity.Property(e => e.Codigo)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_TipoMedioPago_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(50)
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
