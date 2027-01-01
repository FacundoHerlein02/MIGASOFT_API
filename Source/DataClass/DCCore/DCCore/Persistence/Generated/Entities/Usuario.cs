using System;
using System.Collections.Generic;

namespace DCCore.Persistence.Generated.Entities;

public partial class Usuario
{
    public int Id { get; set; }

    public string NombreUsuario { get; set; } = null!;

    public string Nombre { get; set; } = null!;

    public string Apellido { get; set; } = null!;

    public string? Email { get; set; }

    public string? ClaveHash { get; set; }

    public bool DebeCambiarClave { get; set; }

    public DateTime? ClaveCambiadaDateUtc { get; set; }

    public int IntentosFallidos { get; set; }

    public DateTime? BloqueadoHastaDateUtc { get; set; }

    public DateTime? UltimoIngresoDateUtc { get; set; }

    public Guid SecurityStamp { get; set; }

    public bool EsSistema { get; set; }

    public bool Activo { get; set; }

    public int CreateUserId { get; set; }

    public DateTime CreatedDateUtc { get; set; }

    public int? UpdatedUserId { get; set; }

    public DateTime? UpdatedDateUtc { get; set; }

    public bool IsDeleted { get; set; }

    public int? DeletedUserId { get; set; }

    public DateTime? DeletedDateUtc { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual ICollection<AlicuotaIVA> AlicuotaIVACreateUser { get; set; } = new List<AlicuotaIVA>();

    public virtual ICollection<AlicuotaIVA> AlicuotaIVADeletedUser { get; set; } = new List<AlicuotaIVA>();

    public virtual ICollection<AlicuotaIVA> AlicuotaIVAUpdatedUser { get; set; } = new List<AlicuotaIVA>();

    public virtual ICollection<ArticuloCodigo> ArticuloCodigoCreateUser { get; set; } = new List<ArticuloCodigo>();

    public virtual ICollection<ArticuloCodigo> ArticuloCodigoDeletedUser { get; set; } = new List<ArticuloCodigo>();

    public virtual ICollection<ArticuloCodigo> ArticuloCodigoUpdatedUser { get; set; } = new List<ArticuloCodigo>();

    public virtual ICollection<Articulo> ArticuloCreateUser { get; set; } = new List<Articulo>();

    public virtual ICollection<Articulo> ArticuloDeletedUser { get; set; } = new List<Articulo>();

    public virtual ICollection<ArticuloKardex> ArticuloKardex { get; set; } = new List<ArticuloKardex>();

    public virtual ICollection<ArticuloStock> ArticuloStockCreateUser { get; set; } = new List<ArticuloStock>();

    public virtual ICollection<ArticuloStock> ArticuloStockUpdatedUser { get; set; } = new List<ArticuloStock>();

    public virtual ICollection<ArticuloTipo> ArticuloTipoCreateUser { get; set; } = new List<ArticuloTipo>();

    public virtual ICollection<ArticuloTipo> ArticuloTipoDeletedUser { get; set; } = new List<ArticuloTipo>();

    public virtual ICollection<ArticuloTipo> ArticuloTipoUpdatedUser { get; set; } = new List<ArticuloTipo>();

    public virtual ICollection<Articulo> ArticuloUpdatedUser { get; set; } = new List<Articulo>();

    public virtual ICollection<AutorizacionVenta> AutorizacionVentaAnuladoUser { get; set; } = new List<AutorizacionVenta>();

    public virtual ICollection<AutorizacionVenta> AutorizacionVentaCreateUser { get; set; } = new List<AutorizacionVenta>();

    public virtual ICollection<AutorizacionVenta> AutorizacionVentaUsadoUser { get; set; } = new List<AutorizacionVenta>();

    public virtual ICollection<Banco> BancoCreateUser { get; set; } = new List<Banco>();

    public virtual ICollection<Banco> BancoDeletedUser { get; set; } = new List<Banco>();

    public virtual ICollection<Banco> BancoUpdatedUser { get; set; } = new List<Banco>();

    public virtual ICollection<CategoriaIVA> CategoriaIVACreateUser { get; set; } = new List<CategoriaIVA>();

    public virtual ICollection<CategoriaIVA> CategoriaIVADeletedUser { get; set; } = new List<CategoriaIVA>();

    public virtual ICollection<CategoriaIVA> CategoriaIVAUpdatedUser { get; set; } = new List<CategoriaIVA>();

    public virtual ICollection<Cheque> ChequeCreateUser { get; set; } = new List<Cheque>();

    public virtual ICollection<ChequeKardex> ChequeKardex { get; set; } = new List<ChequeKardex>();

    public virtual ICollection<ChequeKardexTipoMov> ChequeKardexTipoMovCreateUser { get; set; } = new List<ChequeKardexTipoMov>();

    public virtual ICollection<ChequeKardexTipoMov> ChequeKardexTipoMovDeletedUser { get; set; } = new List<ChequeKardexTipoMov>();

    public virtual ICollection<ChequeKardexTipoMov> ChequeKardexTipoMovUpdatedUser { get; set; } = new List<ChequeKardexTipoMov>();

    public virtual ICollection<Cheque> ChequeUpdatedUser { get; set; } = new List<Cheque>();

    public virtual ICollection<ClienteContacto> ClienteContactoCreateUser { get; set; } = new List<ClienteContacto>();

    public virtual ICollection<ClienteContacto> ClienteContactoDeletedUser { get; set; } = new List<ClienteContacto>();

    public virtual ICollection<ClienteContacto> ClienteContactoUpdatedUser { get; set; } = new List<ClienteContacto>();

    public virtual ICollection<Cliente> ClienteCreateUser { get; set; } = new List<Cliente>();

    public virtual ICollection<ClienteCuentaCorrienteAutorizado> ClienteCuentaCorrienteAutorizadoCreateUser { get; set; } = new List<ClienteCuentaCorrienteAutorizado>();

    public virtual ICollection<ClienteCuentaCorrienteAutorizado> ClienteCuentaCorrienteAutorizadoDeletedUser { get; set; } = new List<ClienteCuentaCorrienteAutorizado>();

    public virtual ICollection<ClienteCuentaCorrienteAutorizado> ClienteCuentaCorrienteAutorizadoUpdatedUser { get; set; } = new List<ClienteCuentaCorrienteAutorizado>();

    public virtual ICollection<ClienteCuentaCorriente> ClienteCuentaCorrienteCreateUser { get; set; } = new List<ClienteCuentaCorriente>();

    public virtual ICollection<ClienteCuentaCorriente> ClienteCuentaCorrienteDeletedUser { get; set; } = new List<ClienteCuentaCorriente>();

    public virtual ICollection<ClienteCuentaCorrienteLimiteCambio> ClienteCuentaCorrienteLimiteCambio { get; set; } = new List<ClienteCuentaCorrienteLimiteCambio>();

    public virtual ICollection<ClienteCuentaCorriente> ClienteCuentaCorrienteUpdatedUser { get; set; } = new List<ClienteCuentaCorriente>();

    public virtual ICollection<Cliente> ClienteDeletedUser { get; set; } = new List<Cliente>();

    public virtual ICollection<ClienteDireccion> ClienteDireccionCreateUser { get; set; } = new List<ClienteDireccion>();

    public virtual ICollection<ClienteDireccion> ClienteDireccionDeletedUser { get; set; } = new List<ClienteDireccion>();

    public virtual ICollection<ClienteDireccion> ClienteDireccionUpdatedUser { get; set; } = new List<ClienteDireccion>();

    public virtual ICollection<ClienteEnvaseSaldo> ClienteEnvaseSaldoCreateUser { get; set; } = new List<ClienteEnvaseSaldo>();

    public virtual ICollection<ClienteEnvaseSaldo> ClienteEnvaseSaldoUpdatedUser { get; set; } = new List<ClienteEnvaseSaldo>();

    public virtual ICollection<ClienteListaPrecio> ClienteListaPrecioCreateUser { get; set; } = new List<ClienteListaPrecio>();

    public virtual ICollection<ClienteListaPrecio> ClienteListaPrecioDeletedUser { get; set; } = new List<ClienteListaPrecio>();

    public virtual ICollection<ClienteListaPrecio> ClienteListaPrecioUpdatedUser { get; set; } = new List<ClienteListaPrecio>();

    public virtual ICollection<Cliente> ClienteUpdatedUser { get; set; } = new List<Cliente>();

    public virtual ICollection<ComprobanteCAE> ComprobanteCAE { get; set; } = new List<ComprobanteCAE>();

    public virtual ICollection<ComprobanteDetalle> ComprobanteDetalle { get; set; } = new List<ComprobanteDetalle>();

    public virtual ICollection<ComprobanteMedioPago> ComprobanteMedioPago { get; set; } = new List<ComprobanteMedioPago>();

    public virtual ICollection<ComprobanteVencimiento> ComprobanteVencimiento { get; set; } = new List<ComprobanteVencimiento>();

    public virtual ICollection<CondicionVenta> CondicionVentaCreateUser { get; set; } = new List<CondicionVenta>();

    public virtual ICollection<CondicionVenta> CondicionVentaDeletedUser { get; set; } = new List<CondicionVenta>();

    public virtual ICollection<CondicionVenta> CondicionVentaUpdatedUser { get; set; } = new List<CondicionVenta>();

    public virtual Usuario CreateUser { get; set; } = null!;

    public virtual Usuario? DeletedUser { get; set; }

    public virtual ICollection<Documento> DocumentoAnuladoUser { get; set; } = new List<Documento>();

    public virtual ICollection<Documento> DocumentoCreateUser { get; set; } = new List<Documento>();

    public virtual ICollection<DocumentoTributo> DocumentoTributo { get; set; } = new List<DocumentoTributo>();

    public virtual ICollection<Envase> EnvaseCreateUser { get; set; } = new List<Envase>();

    public virtual ICollection<Envase> EnvaseDeletedUser { get; set; } = new List<Envase>();

    public virtual ICollection<EnvaseKardex> EnvaseKardex { get; set; } = new List<EnvaseKardex>();

    public virtual ICollection<EnvaseKardexTipoMov> EnvaseKardexTipoMovCreateUser { get; set; } = new List<EnvaseKardexTipoMov>();

    public virtual ICollection<EnvaseKardexTipoMov> EnvaseKardexTipoMovDeletedUser { get; set; } = new List<EnvaseKardexTipoMov>();

    public virtual ICollection<EnvaseKardexTipoMov> EnvaseKardexTipoMovUpdatedUser { get; set; } = new List<EnvaseKardexTipoMov>();

    public virtual ICollection<EnvaseStock> EnvaseStockCreateUser { get; set; } = new List<EnvaseStock>();

    public virtual ICollection<EnvaseStock> EnvaseStockUpdatedUser { get; set; } = new List<EnvaseStock>();

    public virtual ICollection<Envase> EnvaseUpdatedUser { get; set; } = new List<Envase>();

    public virtual ICollection<Grupo> GrupoCreateUser { get; set; } = new List<Grupo>();

    public virtual ICollection<Grupo> GrupoDeletedUser { get; set; } = new List<Grupo>();

    public virtual ICollection<GrupoPermiso> GrupoPermisoCreateUser { get; set; } = new List<GrupoPermiso>();

    public virtual ICollection<GrupoPermiso> GrupoPermisoDeletedUser { get; set; } = new List<GrupoPermiso>();

    public virtual ICollection<Grupo> GrupoUpdatedUser { get; set; } = new List<Grupo>();

    public virtual ICollection<Imputacion> ImputacionAnuladoUser { get; set; } = new List<Imputacion>();

    public virtual ICollection<Imputacion> ImputacionCreateUser { get; set; } = new List<Imputacion>();

    public virtual ICollection<Usuario> InverseCreateUser { get; set; } = new List<Usuario>();

    public virtual ICollection<Usuario> InverseDeletedUser { get; set; } = new List<Usuario>();

    public virtual ICollection<Usuario> InverseUpdatedUser { get; set; } = new List<Usuario>();

    public virtual ICollection<ListaPrecio> ListaPrecioCreateUser { get; set; } = new List<ListaPrecio>();

    public virtual ICollection<ListaPrecio> ListaPrecioDeletedUser { get; set; } = new List<ListaPrecio>();

    public virtual ICollection<ListaPrecioDetalle> ListaPrecioDetalleCreateUser { get; set; } = new List<ListaPrecioDetalle>();

    public virtual ICollection<ListaPrecioDetalle> ListaPrecioDetalleDeletedUser { get; set; } = new List<ListaPrecioDetalle>();

    public virtual ICollection<ListaPrecioDetalle> ListaPrecioDetalleUpdatedUser { get; set; } = new List<ListaPrecioDetalle>();

    public virtual ICollection<ListaPrecio> ListaPrecioUpdatedUser { get; set; } = new List<ListaPrecio>();

    public virtual ICollection<Localidad> LocalidadCreateUser { get; set; } = new List<Localidad>();

    public virtual ICollection<Localidad> LocalidadDeletedUser { get; set; } = new List<Localidad>();

    public virtual ICollection<Localidad> LocalidadUpdatedUser { get; set; } = new List<Localidad>();

    public virtual ICollection<MarcaTarjeta> MarcaTarjetaCreateUser { get; set; } = new List<MarcaTarjeta>();

    public virtual ICollection<MarcaTarjeta> MarcaTarjetaDeletedUser { get; set; } = new List<MarcaTarjeta>();

    public virtual ICollection<MarcaTarjeta> MarcaTarjetaUpdatedUser { get; set; } = new List<MarcaTarjeta>();

    public virtual ICollection<Moneda> MonedaCreateUser { get; set; } = new List<Moneda>();

    public virtual ICollection<Moneda> MonedaDeletedUser { get; set; } = new List<Moneda>();

    public virtual ICollection<Moneda> MonedaUpdatedUser { get; set; } = new List<Moneda>();

    public virtual ICollection<Opcion> OpcionCreateUser { get; set; } = new List<Opcion>();

    public virtual ICollection<Opcion> OpcionDeletedUser { get; set; } = new List<Opcion>();

    public virtual ICollection<Opcion> OpcionUpdatedUser { get; set; } = new List<Opcion>();

    public virtual ICollection<Permiso> PermisoCreateUser { get; set; } = new List<Permiso>();

    public virtual ICollection<Permiso> PermisoDeletedUser { get; set; } = new List<Permiso>();

    public virtual ICollection<Permiso> PermisoUpdatedUser { get; set; } = new List<Permiso>();

    public virtual ICollection<PlanFinanciacion> PlanFinanciacionCreateUser { get; set; } = new List<PlanFinanciacion>();

    public virtual ICollection<PlanFinanciacion> PlanFinanciacionDeletedUser { get; set; } = new List<PlanFinanciacion>();

    public virtual ICollection<PlanFinanciacion> PlanFinanciacionUpdatedUser { get; set; } = new List<PlanFinanciacion>();

    public virtual ICollection<Provincia> ProvinciaCreateUser { get; set; } = new List<Provincia>();

    public virtual ICollection<Provincia> ProvinciaDeletedUser { get; set; } = new List<Provincia>();

    public virtual ICollection<Provincia> ProvinciaUpdatedUser { get; set; } = new List<Provincia>();

    public virtual ICollection<PuntoVenta> PuntoVentaCreateUser { get; set; } = new List<PuntoVenta>();

    public virtual ICollection<PuntoVenta> PuntoVentaDeletedUser { get; set; } = new List<PuntoVenta>();

    public virtual ICollection<PuntoVenta> PuntoVentaUpdatedUser { get; set; } = new List<PuntoVenta>();

    public virtual ICollection<SecuenciaNumerica> SecuenciaNumericaCreateUser { get; set; } = new List<SecuenciaNumerica>();

    public virtual ICollection<SecuenciaNumerica> SecuenciaNumericaDeletedUser { get; set; } = new List<SecuenciaNumerica>();

    public virtual ICollection<SecuenciaNumerica> SecuenciaNumericaUpdatedUser { get; set; } = new List<SecuenciaNumerica>();

    public virtual ICollection<SecuenciaObjeto> SecuenciaObjetoCreateUser { get; set; } = new List<SecuenciaObjeto>();

    public virtual ICollection<SecuenciaObjeto> SecuenciaObjetoDeletedUser { get; set; } = new List<SecuenciaObjeto>();

    public virtual ICollection<SecuenciaObjeto> SecuenciaObjetoUpdatedUser { get; set; } = new List<SecuenciaObjeto>();

    public virtual ICollection<Sucursal> SucursalCreateUser { get; set; } = new List<Sucursal>();

    public virtual ICollection<Sucursal> SucursalDeletedUser { get; set; } = new List<Sucursal>();

    public virtual ICollection<Sucursal> SucursalUpdatedUser { get; set; } = new List<Sucursal>();

    public virtual ICollection<TasaMora> TasaMoraCreateUser { get; set; } = new List<TasaMora>();

    public virtual ICollection<TasaMora> TasaMoraDeletedUser { get; set; } = new List<TasaMora>();

    public virtual ICollection<TasaMora> TasaMoraUpdatedUser { get; set; } = new List<TasaMora>();

    public virtual ICollection<TipoComprobante> TipoComprobanteCreateUser { get; set; } = new List<TipoComprobante>();

    public virtual ICollection<TipoComprobante> TipoComprobanteDeletedUser { get; set; } = new List<TipoComprobante>();

    public virtual ICollection<TipoComprobanteGrupo> TipoComprobanteGrupoCreateUser { get; set; } = new List<TipoComprobanteGrupo>();

    public virtual ICollection<TipoComprobanteGrupo> TipoComprobanteGrupoDeletedUser { get; set; } = new List<TipoComprobanteGrupo>();

    public virtual ICollection<TipoComprobanteGrupo> TipoComprobanteGrupoUpdatedUser { get; set; } = new List<TipoComprobanteGrupo>();

    public virtual ICollection<TipoComprobante> TipoComprobanteUpdatedUser { get; set; } = new List<TipoComprobante>();

    public virtual ICollection<TipoContacto> TipoContactoCreateUser { get; set; } = new List<TipoContacto>();

    public virtual ICollection<TipoContacto> TipoContactoDeletedUser { get; set; } = new List<TipoContacto>();

    public virtual ICollection<TipoContacto> TipoContactoUpdatedUser { get; set; } = new List<TipoContacto>();

    public virtual ICollection<TipoDireccion> TipoDireccionCreateUser { get; set; } = new List<TipoDireccion>();

    public virtual ICollection<TipoDireccion> TipoDireccionDeletedUser { get; set; } = new List<TipoDireccion>();

    public virtual ICollection<TipoDireccion> TipoDireccionUpdatedUser { get; set; } = new List<TipoDireccion>();

    public virtual ICollection<TipoMedioPago> TipoMedioPagoCreateUser { get; set; } = new List<TipoMedioPago>();

    public virtual ICollection<TipoMedioPago> TipoMedioPagoDeletedUser { get; set; } = new List<TipoMedioPago>();

    public virtual ICollection<TipoMedioPago> TipoMedioPagoUpdatedUser { get; set; } = new List<TipoMedioPago>();

    public virtual ICollection<TipoTributo> TipoTributoCreateUser { get; set; } = new List<TipoTributo>();

    public virtual ICollection<TipoTributo> TipoTributoDeletedUser { get; set; } = new List<TipoTributo>();

    public virtual ICollection<TipoTributo> TipoTributoUpdatedUser { get; set; } = new List<TipoTributo>();

    public virtual ICollection<UnidadMedida> UnidadMedidaCreateUser { get; set; } = new List<UnidadMedida>();

    public virtual ICollection<UnidadMedida> UnidadMedidaDeletedUser { get; set; } = new List<UnidadMedida>();

    public virtual ICollection<UnidadMedida> UnidadMedidaUpdatedUser { get; set; } = new List<UnidadMedida>();

    public virtual Usuario? UpdatedUser { get; set; }

    public virtual ICollection<UsuarioEventoSeguridad> UsuarioEventoSeguridadActorUser { get; set; } = new List<UsuarioEventoSeguridad>();

    public virtual ICollection<UsuarioEventoSeguridad> UsuarioEventoSeguridadUsuario { get; set; } = new List<UsuarioEventoSeguridad>();

    public virtual ICollection<UsuarioGrupo> UsuarioGrupoCreateUser { get; set; } = new List<UsuarioGrupo>();

    public virtual ICollection<UsuarioGrupo> UsuarioGrupoDeletedUser { get; set; } = new List<UsuarioGrupo>();

    public virtual ICollection<UsuarioGrupo> UsuarioGrupoUsuario { get; set; } = new List<UsuarioGrupo>();

    public virtual ICollection<UsuarioPermiso> UsuarioPermisoCreateUser { get; set; } = new List<UsuarioPermiso>();

    public virtual ICollection<UsuarioPermiso> UsuarioPermisoDeletedUser { get; set; } = new List<UsuarioPermiso>();

    public virtual ICollection<UsuarioPermiso> UsuarioPermisoUpdatedUser { get; set; } = new List<UsuarioPermiso>();

    public virtual ICollection<UsuarioPermiso> UsuarioPermisoUsuario { get; set; } = new List<UsuarioPermiso>();

    public virtual ICollection<UsuarioSesion> UsuarioSesion { get; set; } = new List<UsuarioSesion>();
}
