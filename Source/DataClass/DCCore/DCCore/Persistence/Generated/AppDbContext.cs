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

    public virtual DbSet<ArticuloKardex> ArticuloKardex { get; set; }

    public virtual DbSet<ArticuloStock> ArticuloStock { get; set; }

    public virtual DbSet<ArticuloTipo> ArticuloTipo { get; set; }

    public virtual DbSet<AutorizacionVenta> AutorizacionVenta { get; set; }

    public virtual DbSet<Banco> Banco { get; set; }

    public virtual DbSet<CategoriaIVA> CategoriaIVA { get; set; }

    public virtual DbSet<Cheque> Cheque { get; set; }

    public virtual DbSet<ChequeKardex> ChequeKardex { get; set; }

    public virtual DbSet<ChequeKardexTipoMov> ChequeKardexTipoMov { get; set; }

    public virtual DbSet<Cliente> Cliente { get; set; }

    public virtual DbSet<ClienteContacto> ClienteContacto { get; set; }

    public virtual DbSet<ClienteCuentaCorriente> ClienteCuentaCorriente { get; set; }

    public virtual DbSet<ClienteCuentaCorrienteAutorizado> ClienteCuentaCorrienteAutorizado { get; set; }

    public virtual DbSet<ClienteCuentaCorrienteLimiteCambio> ClienteCuentaCorrienteLimiteCambio { get; set; }

    public virtual DbSet<ClienteDireccion> ClienteDireccion { get; set; }

    public virtual DbSet<ClienteEnvaseSaldo> ClienteEnvaseSaldo { get; set; }

    public virtual DbSet<ClienteListaPrecio> ClienteListaPrecio { get; set; }

    public virtual DbSet<Comprobante> Comprobante { get; set; }

    public virtual DbSet<ComprobanteCAE> ComprobanteCAE { get; set; }

    public virtual DbSet<ComprobanteDetalle> ComprobanteDetalle { get; set; }

    public virtual DbSet<ComprobanteMedioPago> ComprobanteMedioPago { get; set; }

    public virtual DbSet<ComprobanteVencimiento> ComprobanteVencimiento { get; set; }

    public virtual DbSet<CondicionVenta> CondicionVenta { get; set; }

    public virtual DbSet<Documento> Documento { get; set; }

    public virtual DbSet<DocumentoTributo> DocumentoTributo { get; set; }

    public virtual DbSet<Envase> Envase { get; set; }

    public virtual DbSet<EnvaseKardex> EnvaseKardex { get; set; }

    public virtual DbSet<EnvaseKardexTipoMov> EnvaseKardexTipoMov { get; set; }

    public virtual DbSet<EnvaseStock> EnvaseStock { get; set; }

    public virtual DbSet<Grupo> Grupo { get; set; }

    public virtual DbSet<GrupoPermiso> GrupoPermiso { get; set; }

    public virtual DbSet<Imputacion> Imputacion { get; set; }

    public virtual DbSet<ListaPrecio> ListaPrecio { get; set; }

    public virtual DbSet<ListaPrecioDetalle> ListaPrecioDetalle { get; set; }

    public virtual DbSet<Localidad> Localidad { get; set; }

    public virtual DbSet<MarcaTarjeta> MarcaTarjeta { get; set; }

    public virtual DbSet<Moneda> Moneda { get; set; }

    public virtual DbSet<Opcion> Opcion { get; set; }

    public virtual DbSet<Permiso> Permiso { get; set; }

    public virtual DbSet<PlanFinanciacion> PlanFinanciacion { get; set; }

    public virtual DbSet<Provincia> Provincia { get; set; }

    public virtual DbSet<PuntoVenta> PuntoVenta { get; set; }

    public virtual DbSet<SecuenciaNumerica> SecuenciaNumerica { get; set; }

    public virtual DbSet<SecuenciaObjeto> SecuenciaObjeto { get; set; }

    public virtual DbSet<Sucursal> Sucursal { get; set; }

    public virtual DbSet<TasaMora> TasaMora { get; set; }

    public virtual DbSet<TipoComprobante> TipoComprobante { get; set; }

    public virtual DbSet<TipoComprobanteGrupo> TipoComprobanteGrupo { get; set; }

    public virtual DbSet<TipoContacto> TipoContacto { get; set; }

    public virtual DbSet<TipoDireccion> TipoDireccion { get; set; }

    public virtual DbSet<TipoMedioPago> TipoMedioPago { get; set; }

    public virtual DbSet<TipoTributo> TipoTributo { get; set; }

    public virtual DbSet<UnidadMedida> UnidadMedida { get; set; }

    public virtual DbSet<Usuario> Usuario { get; set; }

    public virtual DbSet<UsuarioEventoSeguridad> UsuarioEventoSeguridad { get; set; }

    public virtual DbSet<UsuarioGrupo> UsuarioGrupo { get; set; }

    public virtual DbSet<UsuarioPermiso> UsuarioPermiso { get; set; }

    public virtual DbSet<UsuarioSesion> UsuarioSesion { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AlicuotaIVA>(entity =>
        {
            entity.HasIndex(e => e.Alicuota, "UX_AlicuotaIVA_Alicuota")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.CodigoArca, "UX_AlicuotaIVA_CodigoArca")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Alicuota).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_AlicuotaIVA_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.CreateUser).WithMany(p => p.AlicuotaIVACreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AlicuotaIVA_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.AlicuotaIVADeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_AlicuotaIVA_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.AlicuotaIVAUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_AlicuotaIVA_UpdatedUser");
        });

        modelBuilder.Entity<Articulo>(entity =>
        {
            entity.HasIndex(e => e.AlicuotaIVAId, "IX_Articulo_AlicuotaIVAId");

            entity.HasIndex(e => e.ArticuloTipoId, "IX_Articulo_ArticuloTipoId");

            entity.HasIndex(e => e.UnidadMedidaId, "IX_Articulo_UnidadMedidaId");

            entity.HasIndex(e => e.Codigo, "UX_Articulo_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.ArticuloTipoId)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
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
            entity.Property(e => e.TratamientoIVA)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength()
                .HasDefaultValue("G", "DF_Articulo_TratamientoIVA");
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.AlicuotaIVA).WithMany(p => p.Articulo)
                .HasForeignKey(d => d.AlicuotaIVAId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Articulo_AlicuotaIVA");

            entity.HasOne(d => d.ArticuloTipo).WithMany(p => p.Articulo)
                .HasForeignKey(d => d.ArticuloTipoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Articulo_ArticuloTipo");

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ArticuloCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Articulo_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.ArticuloDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_Articulo_DeletedUser");

            entity.HasOne(d => d.UnidadMedida).WithMany(p => p.Articulo)
                .HasForeignKey(d => d.UnidadMedidaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Articulo_UnidadMedida");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.ArticuloUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_Articulo_UpdatedUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ArticuloCodigoCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ArticuloCodigo_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.ArticuloCodigoDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_ArticuloCodigo_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.ArticuloCodigoUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_ArticuloCodigo_UpdatedUser");
        });

        modelBuilder.Entity<ArticuloKardex>(entity =>
        {
            entity.HasIndex(e => new { e.ArticuloId, e.SucursalId, e.FechaMovimiento }, "IX_ArticuloKardex_Articulo_Sucursal_Fecha").IsDescending(false, false, true);

            entity.HasIndex(e => new { e.SucursalId, e.FechaMovimiento }, "IX_ArticuloKardex_Sucursal_Fecha").IsDescending(false, true);

            entity.HasIndex(e => new { e.DocumentoId, e.DocumentoLinea }, "UX_ArticuloKardex_Documento_Linea").IsUnique();

            entity.Property(e => e.Cantidad).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ArticuloKardex_CreatedDate");
            entity.Property(e => e.FechaMovimiento).HasPrecision(3);
            entity.Property(e => e.Impacto)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();

            entity.HasOne(d => d.Articulo).WithMany(p => p.ArticuloKardex)
                .HasForeignKey(d => d.ArticuloId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ArticuloKardex_Articulo");

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ArticuloKardex)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ArticuloKardex_CreateUser");

            entity.HasOne(d => d.Documento).WithMany(p => p.ArticuloKardex)
                .HasForeignKey(d => d.DocumentoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ArticuloKardex_Documento");

            entity.HasOne(d => d.Sucursal).WithMany(p => p.ArticuloKardex)
                .HasForeignKey(d => d.SucursalId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ArticuloKardex_Sucursal");
        });

        modelBuilder.Entity<ArticuloStock>(entity =>
        {
            entity.HasIndex(e => e.ArticuloId, "IX_ArticuloStock_ArticuloId");

            entity.HasIndex(e => new { e.SucursalId, e.ArticuloId }, "UQ_ArticuloStock_Sucursal_Articulo").IsUnique();

            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ArticuloStock_CreatedDate");
            entity.Property(e => e.Stock).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.Articulo).WithMany(p => p.ArticuloStock)
                .HasForeignKey(d => d.ArticuloId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ArticuloStock_Articulo");

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ArticuloStockCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ArticuloStock_CreateUser");

            entity.HasOne(d => d.Sucursal).WithMany(p => p.ArticuloStock)
                .HasForeignKey(d => d.SucursalId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ArticuloStock_Sucursal");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.ArticuloStockUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_ArticuloStock_UpdatedUser");
        });

        modelBuilder.Entity<ArticuloTipo>(entity =>
        {
            entity.HasIndex(e => e.Descripcion, "UX_ArticuloTipo_Descripcion")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Id)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ArticuloTipo_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ArticuloTipoCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ArticuloTipo_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.ArticuloTipoDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_ArticuloTipo_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.ArticuloTipoUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_ArticuloTipo_UpdatedUser");
        });

        modelBuilder.Entity<AutorizacionVenta>(entity =>
        {
            entity.HasIndex(e => new { e.ClienteId, e.Motivo, e.ExpiraDateUtc }, "IX_AutorizacionVenta_Cliente_SinUsar").HasFilter("([ComprobanteId] IS NULL AND [AnuladoDateUtc] IS NULL)");

            entity.HasIndex(e => new { e.ComprobanteId, e.Motivo }, "UX_AutorizacionVenta_Comprobante_Motivo")
                .IsUnique()
                .HasFilter("([ComprobanteId] IS NOT NULL)");

            entity.Property(e => e.AnuladoDateUtc).HasPrecision(3);
            entity.Property(e => e.CodigoHash)
                .HasMaxLength(32)
                .IsFixedLength();
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_AutorizacionVenta_CreatedDate");
            entity.Property(e => e.ExpiraDateUtc).HasPrecision(3);
            entity.Property(e => e.ImporteMaximo).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.ImporteUsado).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Motivo)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.Observaciones)
                .HasMaxLength(200)
                .IsUnicode(false);
            entity.Property(e => e.PorcentajeMaximo).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.PorcentajeUsado).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.UsadoDateUtc).HasPrecision(3);

            entity.HasOne(d => d.AnuladoUser).WithMany(p => p.AutorizacionVentaAnuladoUser)
                .HasForeignKey(d => d.AnuladoUserId)
                .HasConstraintName("FK_AutorizacionVenta_AnuladoUser");

            entity.HasOne(d => d.ClienteCuentaCorriente).WithMany(p => p.AutorizacionVenta)
                .HasForeignKey(d => d.ClienteCuentaCorrienteId)
                .HasConstraintName("FK_AutorizacionVenta_Cuenta");

            entity.HasOne(d => d.Cliente).WithMany(p => p.AutorizacionVenta)
                .HasForeignKey(d => d.ClienteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AutorizacionVenta_Cliente");

            entity.HasOne(d => d.Comprobante).WithMany(p => p.AutorizacionVenta)
                .HasForeignKey(d => d.ComprobanteId)
                .HasConstraintName("FK_AutorizacionVenta_Comprobante");

            entity.HasOne(d => d.CreateUser).WithMany(p => p.AutorizacionVentaCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AutorizacionVenta_CreateUser");

            entity.HasOne(d => d.UsadoUser).WithMany(p => p.AutorizacionVentaUsadoUser)
                .HasForeignKey(d => d.UsadoUserId)
                .HasConstraintName("FK_AutorizacionVenta_UsadoUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.BancoCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Banco_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.BancoDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_Banco_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.BancoUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_Banco_UpdatedUser");
        });

        modelBuilder.Entity<CategoriaIVA>(entity =>
        {
            entity.HasIndex(e => e.Codigo, "UX_CategoriaIVA_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.CodigoArca, "UX_CategoriaIVA_CodigoArca")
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
            entity.Property(e => e.LetraFactura)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.CreateUser).WithMany(p => p.CategoriaIVACreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CategoriaIVA_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.CategoriaIVADeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_CategoriaIVA_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.CategoriaIVAUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_CategoriaIVA_UpdatedUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ChequeCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Cheque_CreateUser");

            entity.HasOne(d => d.Moneda).WithMany(p => p.Cheque)
                .HasForeignKey(d => d.MonedaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Cheque_Moneda");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.ChequeUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_Cheque_UpdatedUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ChequeKardex)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ChequeKardex_CreateUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ChequeKardexTipoMovCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ChequeKardexTipoMov_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.ChequeKardexTipoMovDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_ChequeKardexTipoMov_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.ChequeKardexTipoMovUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_ChequeKardexTipoMov_UpdatedUser");
        });

        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.HasIndex(e => e.CategoriaIVAId, "IX_Cliente_CategoriaIVAId").HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.CUIT, "UX_Cliente_CUIT")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0) AND [EsConsumidorFinal]=(0))");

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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ClienteCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Cliente_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.ClienteDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_Cliente_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.ClienteUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_Cliente_UpdatedUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ClienteContactoCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteContacto_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.ClienteContactoDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_ClienteContacto_DeletedUser");

            entity.HasOne(d => d.TipoContacto).WithMany(p => p.ClienteContacto)
                .HasForeignKey(d => d.TipoContactoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteContacto_TipoContacto");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.ClienteContactoUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_ClienteContacto_UpdatedUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ClienteCuentaCorrienteCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteCuentaCorriente_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.ClienteCuentaCorrienteDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_ClienteCuentaCorriente_DeletedUser");

            entity.HasOne(d => d.Moneda).WithMany(p => p.ClienteCuentaCorriente)
                .HasForeignKey(d => d.MonedaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteCuentaCorriente_Moneda");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.ClienteCuentaCorrienteUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_ClienteCuentaCorriente_UpdatedUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ClienteCuentaCorrienteAutorizadoCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteCuentaCorrienteAutorizado_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.ClienteCuentaCorrienteAutorizadoDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_ClienteCuentaCorrienteAutorizado_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.ClienteCuentaCorrienteAutorizadoUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_ClienteCuentaCorrienteAutorizado_UpdatedUser");
        });

        modelBuilder.Entity<ClienteCuentaCorrienteLimiteCambio>(entity =>
        {
            entity.HasIndex(e => new { e.ClienteCuentaCorrienteId, e.CreatedDateUtc }, "IX_ClienteCuentaCorrienteLimiteCambio_Cuenta");

            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ClienteCuentaCorrienteLimiteCambio_CreatedDate");
            entity.Property(e => e.LimiteAnterior).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.LimiteNuevo).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.ClienteCuentaCorriente).WithMany(p => p.ClienteCuentaCorrienteLimiteCambio)
                .HasForeignKey(d => d.ClienteCuentaCorrienteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteCuentaCorrienteLimiteCambio_Cuenta");

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ClienteCuentaCorrienteLimiteCambio)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteCuentaCorrienteLimiteCambio_CreateUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ClienteDireccionCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteDireccion_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.ClienteDireccionDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_ClienteDireccion_DeletedUser");

            entity.HasOne(d => d.Localidad).WithMany(p => p.ClienteDireccion)
                .HasForeignKey(d => d.LocalidadId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteDireccion_Localidad");

            entity.HasOne(d => d.TipoDireccion).WithMany(p => p.ClienteDireccion)
                .HasForeignKey(d => d.TipoDireccionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteDireccion_TipoDireccion");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.ClienteDireccionUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_ClienteDireccion_UpdatedUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ClienteEnvaseSaldoCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteEnvaseSaldo_CreateUser");

            entity.HasOne(d => d.Envase).WithMany(p => p.ClienteEnvaseSaldo)
                .HasForeignKey(d => d.EnvaseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteEnvaseSaldo_Envase");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.ClienteEnvaseSaldoUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_ClienteEnvaseSaldo_UpdatedUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ClienteListaPrecioCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteListaPrecio_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.ClienteListaPrecioDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_ClienteListaPrecio_DeletedUser");

            entity.HasOne(d => d.ListaPrecio).WithMany(p => p.ClienteListaPrecio)
                .HasForeignKey(d => d.ListaPrecioId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ClienteListaPrecio_ListaPrecio");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.ClienteListaPrecioUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_ClienteListaPrecio_UpdatedUser");
        });

        modelBuilder.Entity<Comprobante>(entity =>
        {
            entity.HasIndex(e => e.ClienteCuentaCorrienteId, "IX_Comprobante_ClienteCuentaCorrienteId").HasFilter("([ClienteCuentaCorrienteId] IS NOT NULL)");

            entity.HasIndex(e => e.ClienteId, "IX_Comprobante_ClienteId");

            entity.HasIndex(e => e.ClaveEmision, "UX_Comprobante_ClaveEmision")
                .IsUnique()
                .HasFilter("([ClaveEmision] IS NOT NULL)");

            entity.Property(e => e.Id).ValueGeneratedNever();
            entity.Property(e => e.AfectaStock).HasDefaultValue(true, "DF_Comprobante_AfectaStock");
            entity.Property(e => e.CAE)
                .HasMaxLength(14)
                .IsUnicode(false);
            entity.Property(e => e.CantidadCuotas).HasDefaultValue((short)1, "DF_Comprobante_CantidadCuotas");
            entity.Property(e => e.Cotizacion)
                .HasDefaultValue(1m, "DF_Comprobante_Cotizacion")
                .HasColumnType("decimal(18, 6)");
            entity.Property(e => e.Descuento).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Exento).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.IVA).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.NetoGravado).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.NoGravado).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.OtrosTributos).HasColumnType("decimal(18, 2)");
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

            entity.HasOne(d => d.CondicionVenta).WithMany(p => p.Comprobante)
                .HasForeignKey(d => d.CondicionVentaId)
                .HasConstraintName("FK_Comprobante_CondicionVenta");

            entity.HasOne(d => d.IdNavigation).WithOne(p => p.Comprobante)
                .HasForeignKey<Comprobante>(d => d.Id)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Comprobante_Documento");

            entity.HasOne(d => d.Moneda).WithMany(p => p.Comprobante)
                .HasForeignKey(d => d.MonedaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Comprobante_Moneda");

            entity.HasOne(d => d.PlanFinanciacion).WithMany(p => p.Comprobante)
                .HasForeignKey(d => d.PlanFinanciacionId)
                .HasConstraintName("FK_Comprobante_PlanFinanciacion");

            entity.HasOne(d => d.ReceptorCategoriaIVA).WithMany(p => p.Comprobante)
                .HasForeignKey(d => d.ReceptorCategoriaIVAId)
                .HasConstraintName("FK_Comprobante_ReceptorCategoriaIVA");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ComprobanteCAE)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ComprobanteCAE_CreateUser");
        });

        modelBuilder.Entity<ComprobanteDetalle>(entity =>
        {
            entity.HasIndex(e => e.ArticuloId, "IX_ComprobanteDetalle_ArticuloId");

            entity.HasIndex(e => e.DetalleOrigenId, "IX_ComprobanteDetalle_DetalleOrigenId").HasFilter("([DetalleOrigenId] IS NOT NULL)");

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
            entity.Property(e => e.TipoRenglon)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.TratamientoIVA)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.UnidadSimbolo)
                .HasMaxLength(10)
                .IsUnicode(false);

            entity.HasOne(d => d.AlicuotaIVANavigation).WithMany(p => p.ComprobanteDetalle)
                .HasForeignKey(d => d.AlicuotaIVAId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ComprobanteDetalle_AlicuotaIVA");

            entity.HasOne(d => d.Articulo).WithMany(p => p.ComprobanteDetalle)
                .HasForeignKey(d => d.ArticuloId)
                .HasConstraintName("FK_ComprobanteDetalle_Articulo");

            entity.HasOne(d => d.Comprobante).WithMany(p => p.ComprobanteDetalle)
                .HasForeignKey(d => d.ComprobanteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ComprobanteDetalle_Comprobante");

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ComprobanteDetalle)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ComprobanteDetalle_CreateUser");

            entity.HasOne(d => d.DetalleOrigen).WithMany(p => p.InverseDetalleOrigen)
                .HasForeignKey(d => d.DetalleOrigenId)
                .HasConstraintName("FK_ComprobanteDetalle_DetalleOrigen");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ComprobanteMedioPago)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ComprobanteMedioPago_CreateUser");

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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ComprobanteVencimiento)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ComprobanteVencimiento_CreateUser");
        });

        modelBuilder.Entity<CondicionVenta>(entity =>
        {
            entity.HasIndex(e => e.Codigo, "UX_CondicionVenta_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.Descripcion, "UX_CondicionVenta_Descripcion")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_CondicionVenta_Activo");
            entity.Property(e => e.Codigo)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_CondicionVenta_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.DescuentoPorcentaje).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.CreateUser).WithMany(p => p.CondicionVentaCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CondicionVenta_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.CondicionVentaDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_CondicionVenta_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.CondicionVentaUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_CondicionVenta_UpdatedUser");
        });

        modelBuilder.Entity<Documento>(entity =>
        {
            entity.HasIndex(e => e.DocumentoOrigenId, "IX_Documento_DocumentoOrigenId").HasFilter("([DocumentoOrigenId] IS NOT NULL)");

            entity.HasIndex(e => e.Fecha, "IX_Documento_Fecha");

            entity.HasIndex(e => new { e.Prefijo, e.Numero }, "IX_Documento_Prefijo_Numero").HasFilter("([Prefijo] IS NOT NULL)");

            entity.HasIndex(e => new { e.PuntoVenta, e.Numero }, "IX_Documento_PuntoVenta_Numero").HasFilter("([PuntoVenta] IS NOT NULL)");

            entity.HasIndex(e => new { e.SucursalId, e.Fecha }, "IX_Documento_Sucursal_Fecha");

            entity.HasIndex(e => new { e.TipoComprobanteId, e.Fecha }, "IX_Documento_TipoComprobante_Fecha");

            entity.HasIndex(e => new { e.SecuenciaNumericaId, e.Numero }, "UX_Documento_Secuencia_Numero").IsUnique();

            entity.HasIndex(e => new { e.TipoComprobanteId, e.PuntoVenta, e.Prefijo, e.Anio, e.Numero }, "UX_Documento_Tipo_Serie_Numero").IsUnique();

            entity.Property(e => e.AnuladoDateUtc).HasPrecision(3);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Documento_CreatedDate");
            entity.Property(e => e.MotivoAnulacion)
                .HasMaxLength(200)
                .IsUnicode(false);
            entity.Property(e => e.Observaciones)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.Prefijo)
                .HasMaxLength(10)
                .IsUnicode(false);

            entity.HasOne(d => d.AnuladoUser).WithMany(p => p.DocumentoAnuladoUser)
                .HasForeignKey(d => d.AnuladoUserId)
                .HasConstraintName("FK_Documento_AnuladoUser");

            entity.HasOne(d => d.CreateUser).WithMany(p => p.DocumentoCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Documento_CreateUser");

            entity.HasOne(d => d.DocumentoOrigen).WithMany(p => p.InverseDocumentoOrigen)
                .HasForeignKey(d => d.DocumentoOrigenId)
                .HasConstraintName("FK_Documento_DocumentoOrigen");

            entity.HasOne(d => d.SecuenciaNumerica).WithMany(p => p.Documento)
                .HasForeignKey(d => d.SecuenciaNumericaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Documento_SecuenciaNumerica");

            entity.HasOne(d => d.Sucursal).WithMany(p => p.Documento)
                .HasForeignKey(d => d.SucursalId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Documento_Sucursal");

            entity.HasOne(d => d.TipoComprobante).WithMany(p => p.Documento)
                .HasForeignKey(d => d.TipoComprobanteId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Documento_TipoComprobante");
        });

        modelBuilder.Entity<DocumentoTributo>(entity =>
        {
            entity.HasIndex(e => new { e.TipoTributoId, e.ProvinciaId }, "IX_DocumentoTributo_TipoTributo_Provincia");

            entity.HasIndex(e => new { e.DocumentoId, e.TipoTributoId, e.ProvinciaId, e.Descripcion }, "UX_DocumentoTributo_Documento_Tipo_Provincia").IsUnique();

            entity.Property(e => e.Alicuota).HasColumnType("decimal(7, 4)");
            entity.Property(e => e.BaseImponible).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_DocumentoTributo_CreatedDate");
            entity.Property(e => e.Descripcion)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.Importe).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.CreateUser).WithMany(p => p.DocumentoTributo)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DocumentoTributo_CreateUser");

            entity.HasOne(d => d.Documento).WithMany(p => p.DocumentoTributo)
                .HasForeignKey(d => d.DocumentoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DocumentoTributo_Documento");

            entity.HasOne(d => d.Provincia).WithMany(p => p.DocumentoTributo)
                .HasForeignKey(d => d.ProvinciaId)
                .HasConstraintName("FK_DocumentoTributo_Provincia");

            entity.HasOne(d => d.TipoTributo).WithMany(p => p.DocumentoTributo)
                .HasForeignKey(d => d.TipoTributoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DocumentoTributo_TipoTributo");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.EnvaseCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Envase_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.EnvaseDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_Envase_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.EnvaseUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_Envase_UpdatedUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.EnvaseKardex)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_EnvaseKardex_CreateUser");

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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.EnvaseKardexTipoMovCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_EnvaseKardexTipoMov_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.EnvaseKardexTipoMovDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_EnvaseKardexTipoMov_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.EnvaseKardexTipoMovUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_EnvaseKardexTipoMov_UpdatedUser");
        });

        modelBuilder.Entity<EnvaseStock>(entity =>
        {
            entity.HasIndex(e => e.EnvaseId, "IX_EnvaseStock_EnvaseId");

            entity.HasIndex(e => new { e.SucursalId, e.EnvaseId }, "UQ_EnvaseStock_Sucursal_Envase").IsUnique();

            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_EnvaseStock_CreatedDate");
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.CreateUser).WithMany(p => p.EnvaseStockCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_EnvaseStock_CreateUser");

            entity.HasOne(d => d.Envase).WithMany(p => p.EnvaseStock)
                .HasForeignKey(d => d.EnvaseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_EnvaseStock_Envase");

            entity.HasOne(d => d.Sucursal).WithMany(p => p.EnvaseStock)
                .HasForeignKey(d => d.SucursalId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_EnvaseStock_Sucursal");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.EnvaseStockUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_EnvaseStock_UpdatedUser");
        });

        modelBuilder.Entity<Grupo>(entity =>
        {
            entity.HasIndex(e => e.Codigo, "UX_Grupo_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.Nombre, "UX_Grupo_Nombre")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_Grupo_Activo");
            entity.Property(e => e.Codigo)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Grupo_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(200)
                .IsUnicode(false);
            entity.Property(e => e.Nombre)
                .HasMaxLength(60)
                .IsUnicode(false);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.CreateUser).WithMany(p => p.GrupoCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Grupo_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.GrupoDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_Grupo_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.GrupoUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_Grupo_UpdatedUser");
        });

        modelBuilder.Entity<GrupoPermiso>(entity =>
        {
            entity.HasIndex(e => e.PermisoId, "IX_GrupoPermiso_PermisoId");

            entity.HasIndex(e => new { e.GrupoId, e.PermisoId }, "UX_GrupoPermiso_GrupoPermiso")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_GrupoPermiso_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.CreateUser).WithMany(p => p.GrupoPermisoCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GrupoPermiso_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.GrupoPermisoDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_GrupoPermiso_DeletedUser");

            entity.HasOne(d => d.Grupo).WithMany(p => p.GrupoPermiso)
                .HasForeignKey(d => d.GrupoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GrupoPermiso_Grupo");

            entity.HasOne(d => d.Permiso).WithMany(p => p.GrupoPermiso)
                .HasForeignKey(d => d.PermisoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_GrupoPermiso_Permiso");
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

            entity.HasOne(d => d.AnuladoUser).WithMany(p => p.ImputacionAnuladoUser)
                .HasForeignKey(d => d.AnuladoUserId)
                .HasConstraintName("FK_Imputacion_AnuladoUser");

            entity.HasOne(d => d.ComprobanteOrigen).WithMany(p => p.Imputacion)
                .HasForeignKey(d => d.ComprobanteOrigenId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Imputacion_ComprobanteOrigen");

            entity.HasOne(d => d.ComprobanteVencimiento).WithMany(p => p.Imputacion)
                .HasForeignKey(d => d.ComprobanteVencimientoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Imputacion_ComprobanteVencimiento");

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ImputacionCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Imputacion_CreateUser");
        });

        modelBuilder.Entity<ListaPrecio>(entity =>
        {
            entity.HasIndex(e => e.MonedaId, "IX_ListaPrecio_MonedaId");

            entity.HasIndex(e => e.Codigo, "UX_ListaPrecio_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.MonedaId, "UX_ListaPrecio_Moneda_Predeterminada")
                .IsUnique()
                .HasFilter("([EsPredeterminada]=(1) AND [IsDeleted]=(0))");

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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ListaPrecioCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ListaPrecio_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.ListaPrecioDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_ListaPrecio_DeletedUser");

            entity.HasOne(d => d.Moneda).WithOne(p => p.ListaPrecio)
                .HasForeignKey<ListaPrecio>(d => d.MonedaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ListaPrecio_Moneda");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.ListaPrecioUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_ListaPrecio_UpdatedUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ListaPrecioDetalleCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ListaPrecioDetalle_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.ListaPrecioDetalleDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_ListaPrecioDetalle_DeletedUser");

            entity.HasOne(d => d.ListaPrecio).WithMany(p => p.ListaPrecioDetalle)
                .HasForeignKey(d => d.ListaPrecioId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ListaPrecioDetalle_ListaPrecio");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.ListaPrecioDetalleUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_ListaPrecioDetalle_UpdatedUser");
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
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.CreateUser).WithMany(p => p.LocalidadCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Localidad_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.LocalidadDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_Localidad_DeletedUser");

            entity.HasOne(d => d.Provincia).WithMany(p => p.Localidad)
                .HasForeignKey(d => d.ProvinciaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Localidad_Provincia");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.LocalidadUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_Localidad_UpdatedUser");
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
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.CreateUser).WithMany(p => p.MarcaTarjetaCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_MarcaTarjeta_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.MarcaTarjetaDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_MarcaTarjeta_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.MarcaTarjetaUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_MarcaTarjeta_UpdatedUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.MonedaCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Moneda_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.MonedaDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_Moneda_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.MonedaUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_Moneda_UpdatedUser");
        });

        modelBuilder.Entity<Opcion>(entity =>
        {
            entity.HasIndex(e => e.PadreId, "IX_Opcion_PadreId");

            entity.HasIndex(e => e.PermisoId, "IX_Opcion_PermisoId");

            entity.HasIndex(e => e.Codigo, "UX_Opcion_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_Opcion_Activo");
            entity.Property(e => e.Codigo)
                .HasMaxLength(60)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Opcion_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(80)
                .IsUnicode(false);
            entity.Property(e => e.Icono)
                .HasMaxLength(40)
                .IsUnicode(false);
            entity.Property(e => e.Tooltip)
                .HasMaxLength(200)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.CreateUser).WithMany(p => p.OpcionCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Opcion_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.OpcionDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_Opcion_DeletedUser");

            entity.HasOne(d => d.Padre).WithMany(p => p.InversePadre)
                .HasForeignKey(d => d.PadreId)
                .HasConstraintName("FK_Opcion_Padre");

            entity.HasOne(d => d.Permiso).WithMany(p => p.Opcion)
                .HasForeignKey(d => d.PermisoId)
                .HasConstraintName("FK_Opcion_Permiso");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.OpcionUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_Opcion_UpdatedUser");
        });

        modelBuilder.Entity<Permiso>(entity =>
        {
            entity.HasIndex(e => e.Codigo, "UX_Permiso_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_Permiso_Activo");
            entity.Property(e => e.Codigo)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Permiso_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(120)
                .IsUnicode(false);
            entity.Property(e => e.Modulo)
                .HasMaxLength(40)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.CreateUser).WithMany(p => p.PermisoCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Permiso_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.PermisoDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_Permiso_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.PermisoUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_Permiso_UpdatedUser");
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
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.CreateUser).WithMany(p => p.PlanFinanciacionCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PlanFinanciacion_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.PlanFinanciacionDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_PlanFinanciacion_DeletedUser");

            entity.HasOne(d => d.MarcaTarjeta).WithMany(p => p.PlanFinanciacion)
                .HasForeignKey(d => d.MarcaTarjetaId)
                .HasConstraintName("FK_PlanFinanciacion_MarcaTarjeta");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.PlanFinanciacionUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_PlanFinanciacion_UpdatedUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.ProvinciaCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Provincia_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.ProvinciaDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_Provincia_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.ProvinciaUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_Provincia_UpdatedUser");
        });

        modelBuilder.Entity<PuntoVenta>(entity =>
        {
            entity.HasIndex(e => e.Numero, "UX_PuntoVenta_Numero").IsUnique();

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_PuntoVenta_Activo");
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_PuntoVenta_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(80)
                .IsUnicode(false);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.CreateUser).WithMany(p => p.PuntoVentaCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PuntoVenta_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.PuntoVentaDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_PuntoVenta_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.PuntoVentaUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_PuntoVenta_UpdatedUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.SecuenciaNumericaCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SecuenciaNumerica_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.SecuenciaNumericaDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_SecuenciaNumerica_DeletedUser");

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

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.SecuenciaNumericaUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_SecuenciaNumerica_UpdatedUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.SecuenciaObjetoCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SecuenciaObjeto_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.SecuenciaObjetoDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_SecuenciaObjeto_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.SecuenciaObjetoUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_SecuenciaObjeto_UpdatedUser");
        });

        modelBuilder.Entity<Sucursal>(entity =>
        {
            entity.HasIndex(e => e.Codigo, "UX_Sucursal_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.Descripcion, "UX_Sucursal_Descripcion")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.Prefijo, "UX_Sucursal_Prefijo").IsUnique();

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
            entity.Property(e => e.Prefijo)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.ClienteConsumidorFinal).WithMany(p => p.Sucursal)
                .HasForeignKey(d => d.ClienteConsumidorFinalId)
                .HasConstraintName("FK_Sucursal_ClienteConsumidorFinal");

            entity.HasOne(d => d.CreateUser).WithMany(p => p.SucursalCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Sucursal_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.SucursalDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_Sucursal_DeletedUser");

            entity.HasOne(d => d.PuntoVenta).WithMany(p => p.Sucursal)
                .HasForeignKey(d => d.PuntoVentaId)
                .HasConstraintName("FK_Sucursal_PuntoVenta");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.SucursalUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_Sucursal_UpdatedUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.TasaMoraCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TasaMora_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.TasaMoraDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_TasaMora_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.TasaMoraUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_TasaMora_UpdatedUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.TipoComprobanteCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TipoComprobante_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.TipoComprobanteDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_TipoComprobante_DeletedUser");

            entity.HasOne(d => d.TipoComprobanteGrupo).WithMany(p => p.TipoComprobante)
                .HasForeignKey(d => d.TipoComprobanteGrupoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TipoComprobante_Grupo");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.TipoComprobanteUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_TipoComprobante_UpdatedUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.TipoComprobanteGrupoCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TipoComprobanteGrupo_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.TipoComprobanteGrupoDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_TipoComprobanteGrupo_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.TipoComprobanteGrupoUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_TipoComprobanteGrupo_UpdatedUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.TipoContactoCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TipoContacto_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.TipoContactoDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_TipoContacto_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.TipoContactoUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_TipoContacto_UpdatedUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.TipoDireccionCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TipoDireccion_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.TipoDireccionDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_TipoDireccion_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.TipoDireccionUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_TipoDireccion_UpdatedUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.TipoMedioPagoCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TipoMedioPago_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.TipoMedioPagoDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_TipoMedioPago_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.TipoMedioPagoUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_TipoMedioPago_UpdatedUser");
        });

        modelBuilder.Entity<TipoTributo>(entity =>
        {
            entity.HasIndex(e => e.Codigo, "UX_TipoTributo_Codigo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.HasIndex(e => e.Descripcion, "UX_TipoTributo_Descripcion")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_TipoTributo_Activo");
            entity.Property(e => e.Codigo)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_TipoTributo_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(60)
                .IsUnicode(false);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.CreateUser).WithMany(p => p.TipoTributoCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TipoTributo_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.TipoTributoDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_TipoTributo_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.TipoTributoUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_TipoTributo_UpdatedUser");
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

            entity.HasOne(d => d.CreateUser).WithMany(p => p.UnidadMedidaCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UnidadMedida_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.UnidadMedidaDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_UnidadMedida_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.UnidadMedidaUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_UnidadMedida_UpdatedUser");
        });

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.HasIndex(e => e.Email, "UX_Usuario_Email")
                .IsUnique()
                .HasFilter("([Email] IS NOT NULL AND [IsDeleted]=(0))");

            entity.HasIndex(e => e.EsSistema, "UX_Usuario_EsSistema")
                .IsUnique()
                .HasFilter("([EsSistema]=(1))");

            entity.HasIndex(e => e.NombreUsuario, "UX_Usuario_NombreUsuario").IsUnique();

            entity.Property(e => e.Activo).HasDefaultValue(true, "DF_Usuario_Activo");
            entity.Property(e => e.Apellido)
                .HasMaxLength(60)
                .IsUnicode(false);
            entity.Property(e => e.BloqueadoHastaDateUtc).HasPrecision(3);
            entity.Property(e => e.ClaveCambiadaDateUtc).HasPrecision(3);
            entity.Property(e => e.ClaveHash)
                .HasMaxLength(256)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Usuario_CreatedDate");
            entity.Property(e => e.DebeCambiarClave).HasDefaultValue(true, "DF_Usuario_DebeCambiarClave");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.Email)
                .HasMaxLength(150)
                .IsUnicode(false);
            entity.Property(e => e.Nombre)
                .HasMaxLength(60)
                .IsUnicode(false);
            entity.Property(e => e.NombreUsuario)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.SecurityStamp).HasDefaultValueSql("(newid())", "DF_Usuario_SecurityStamp");
            entity.Property(e => e.UltimoIngresoDateUtc).HasPrecision(3);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.CreateUser).WithMany(p => p.InverseCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Usuario_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.InverseDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_Usuario_DeletedUser");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.InverseUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_Usuario_UpdatedUser");
        });

        modelBuilder.Entity<UsuarioEventoSeguridad>(entity =>
        {
            entity.HasIndex(e => e.EventoDateUtc, "IX_UsuarioEventoSeguridad_EventoDate");

            entity.HasIndex(e => new { e.UsuarioId, e.EventoDateUtc }, "IX_UsuarioEventoSeguridad_UsuarioId").IsDescending(false, true);

            entity.Property(e => e.Detalle)
                .HasMaxLength(400)
                .IsUnicode(false);
            entity.Property(e => e.EventoDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_UsuarioEventoSeguridad_EventoDate");
            entity.Property(e => e.Ip)
                .HasMaxLength(45)
                .IsUnicode(false);
            entity.Property(e => e.Tipo)
                .HasMaxLength(30)
                .IsUnicode(false);

            entity.HasOne(d => d.ActorUser).WithMany(p => p.UsuarioEventoSeguridadActorUser)
                .HasForeignKey(d => d.ActorUserId)
                .HasConstraintName("FK_UsuarioEventoSeguridad_ActorUser");

            entity.HasOne(d => d.Usuario).WithMany(p => p.UsuarioEventoSeguridadUsuario)
                .HasForeignKey(d => d.UsuarioId)
                .HasConstraintName("FK_UsuarioEventoSeguridad_Usuario");
        });

        modelBuilder.Entity<UsuarioGrupo>(entity =>
        {
            entity.HasIndex(e => e.GrupoId, "IX_UsuarioGrupo_GrupoId");

            entity.HasIndex(e => new { e.UsuarioId, e.GrupoId }, "UX_UsuarioGrupo_UsuarioGrupo")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_UsuarioGrupo_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.CreateUser).WithMany(p => p.UsuarioGrupoCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UsuarioGrupo_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.UsuarioGrupoDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_UsuarioGrupo_DeletedUser");

            entity.HasOne(d => d.Grupo).WithMany(p => p.UsuarioGrupo)
                .HasForeignKey(d => d.GrupoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UsuarioGrupo_Grupo");

            entity.HasOne(d => d.Usuario).WithMany(p => p.UsuarioGrupoUsuario)
                .HasForeignKey(d => d.UsuarioId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UsuarioGrupo_Usuario");
        });

        modelBuilder.Entity<UsuarioPermiso>(entity =>
        {
            entity.HasIndex(e => e.PermisoId, "IX_UsuarioPermiso_PermisoId");

            entity.HasIndex(e => new { e.UsuarioId, e.PermisoId }, "UX_UsuarioPermiso_UsuarioPermiso")
                .IsUnique()
                .HasFilter("([IsDeleted]=(0))");

            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_UsuarioPermiso_CreatedDate");
            entity.Property(e => e.DeletedDateUtc).HasPrecision(3);
            entity.Property(e => e.UpdatedDateUtc).HasPrecision(3);

            entity.HasOne(d => d.CreateUser).WithMany(p => p.UsuarioPermisoCreateUser)
                .HasForeignKey(d => d.CreateUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UsuarioPermiso_CreateUser");

            entity.HasOne(d => d.DeletedUser).WithMany(p => p.UsuarioPermisoDeletedUser)
                .HasForeignKey(d => d.DeletedUserId)
                .HasConstraintName("FK_UsuarioPermiso_DeletedUser");

            entity.HasOne(d => d.Permiso).WithMany(p => p.UsuarioPermiso)
                .HasForeignKey(d => d.PermisoId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UsuarioPermiso_Permiso");

            entity.HasOne(d => d.UpdatedUser).WithMany(p => p.UsuarioPermisoUpdatedUser)
                .HasForeignKey(d => d.UpdatedUserId)
                .HasConstraintName("FK_UsuarioPermiso_UpdatedUser");

            entity.HasOne(d => d.Usuario).WithMany(p => p.UsuarioPermisoUsuario)
                .HasForeignKey(d => d.UsuarioId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UsuarioPermiso_Usuario");
        });

        modelBuilder.Entity<UsuarioSesion>(entity =>
        {
            entity.HasIndex(e => e.FamiliaId, "IX_UsuarioSesion_FamiliaId");

            entity.HasIndex(e => e.UsuarioId, "IX_UsuarioSesion_UsuarioId").HasFilter("([UsadoDateUtc] IS NULL AND [RevocadoDateUtc] IS NULL)");

            entity.HasIndex(e => e.RefreshTokenHash, "UX_UsuarioSesion_RefreshTokenHash").IsUnique();

            entity.Property(e => e.Cliente)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.CreatedDateUtc)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_UsuarioSesion_CreatedDate");
            entity.Property(e => e.ExpiraDateUtc).HasPrecision(3);
            entity.Property(e => e.Ip)
                .HasMaxLength(45)
                .IsUnicode(false);
            entity.Property(e => e.MotivoRevocacion)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.RefreshTokenHash)
                .HasMaxLength(32)
                .IsFixedLength();
            entity.Property(e => e.RevocadoDateUtc).HasPrecision(3);
            entity.Property(e => e.UsadoDateUtc).HasPrecision(3);

            entity.HasOne(d => d.Usuario).WithMany(p => p.UsuarioSesion)
                .HasForeignKey(d => d.UsuarioId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UsuarioSesion_Usuario");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
