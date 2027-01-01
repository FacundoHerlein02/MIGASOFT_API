# AGENTS.md — MIGASOFT_API

ASP.NET Core Web API en .NET 10 con **Clean Architecture** (puertos y adaptadores, nomenclatura Biz/DC).
Este archivo es **exclusivo de la API**. Las reglas comunes a API y UI viven en `../AGENTS.md`.
El dominio, los nombres de clases y los mensajes al usuario van **en español**.

## 0. El versionado es del humano — no lo toques nunca

**NUNCA** ejecutes `git add`, `git commit`, `git commit --amend`, `git rebase`, `git merge`, `git push`,
`git tag`, ni abras pull requests. Lo maneja **siempre** el humano, sin excepción y sin que haga falta que te lo pida.

Dejá los cambios en el *working tree* y reportá qué tocaste. Él decide qué entra.
Git de **solo lectura** sí está permitido para entender el estado: `git status`, `git diff`, `git log`.

## 1. Reglas inquebrantables

- **Regla de dependencias de Clean Architecture:** las dependencias apuntan hacia adentro.
  `Business` no conoce EF Core, `DataClass`, `ApiWeb` ni ASP.NET.
- **El usuario sale del token, nunca del request.** La identidad la da un token que firma la API; todo endpoint
  exige estar autenticado y, salvo los catálogos de solo lectura, un permiso (ver "Seguridad" en §4). Quien opera (el autor de
  la auditoría) sale de `SesionActual.UsuarioId`: ningún request ni query lleva `userId`.
- **Nunca agregues `Version=` a un `<PackageReference>`.** Hay Administración Central de Paquetes: la versión
  vive en `Source/Directory.Packages.props`. No actualices versiones por iniciativa propia.
- **Nunca metas secretos ni valores atados a una máquina al repo:** connection strings, rutas absolutas,
  tokens, `bin/`, `obj/`.
- **Nunca edites `Persistence/Generated/` a mano.** Es salida del scaffold y se sobrescribe (ver §8).
- **No refactorices en grande si no se te pidió.**
- Si una regla no se puede cumplir por una limitación real del código, **decilo explícitamente**.
  Nunca simules que la cumpliste.
- **Los tests acompañan al desarrollo.** Todo cambio de comportamiento (regla, caso de uso, endpoint, validación, script
  SQL, contrato) agrega o actualiza sus tests **en el mismo cambio**, y la suite completa queda en verde. Un test en
  rojo por un bug no se adapta al bug: se corrige el código o se reporta. Guía: `Documentacion/Tests/03_Como_estan_armados.md`.
- **Un test se modifica solo cuando está mal hecho, nunca para que pase.** Editar un test para ponerlo en verde es
  mentirnos: esconde el bug que encontró. Si un test falla, primero se decide quién está mal: si es el código, se corrige
  el código; si el test pide algo que no es la regla (o la regla cambió a pedido del usuario), se corrige el test y se dice
  por qué. Nunca se afloja un assert, se borra un caso, se cambia el valor esperado por el que salió ni se agrega un
  `Skip` para que la suite pase.
- **Tests exigentes, no decorativos.** Un test tiene que poder fallar: se lo ve en rojo antes del cambio (o con una
  mutación del código que prueba) y verifica todo efecto observable de la regla (status, códigos de error, lo que queda
  guardado o lo que no), incluidos los casos borde que la regla nombra. Un test que pasaría igual con el código roto
  (asserts vagos como "no es null" o "status distinto de 500", datos que no ejercitan la rama, un mock que devuelve lo
  que el test espera) no sirve: se reescribe.

## 2. Invariantes del dominio de envases — no las rompas

- `Impacto` del tipo de movimiento: `'S'` suma stock y baja la deuda del cliente; `'R'` resta stock y sube la deuda.
- No se permite stock negativo ni que el cliente quede con envases a favor.
- `Cantidad > 0`, validado en FluentValidation y en un `CHECK` de SQL.
- `ClienteId == 0` o `null` significa ajuste: no toca el saldo del cliente.

### Invariantes de cuenta corriente y autorizados

- Un **autorizado** es un cliente registrado que compra con la cuenta de otro (el **titular**). El autorizado es el
  deudor de lo que compra; el titular **responde** por esa deuda (se le cobra si el autorizado no paga).
- En `Comprobante`: `ClienteId` = **quien compró** (titular o autorizado, a su nombre sale la factura) y
  `ClienteCuentaCorrienteId` = la cuenta que responde.
- Deuda del autorizado = cuotas sin cancelar de los comprobantes **de esa cuenta con su `ClienteId`**. La del titular =
  **toda** la cuenta (la suya y la de sus autorizados). Un recibo del titular puede cancelar cuotas de un autorizado.
- No se desvincula a un autorizado con deuda propia en la cuenta (`CCT_AUTORIZADO_CON_DEUDA`); sí se lo puede
  **suspender** (`Activo = 0`). No se da de baja a un cliente con deuda propia ni con deuda de sus autorizados
  (`CLI_DEUDA_CUENTA_CORRIENTE`).
- Toda compra a cuenta corriente pasa por `RegistradorDeuda` (`BizCuentasCorrientes`), dentro de la transacción de quien emite: la
  cuenta activa y de la misma moneda, el comprador titular o autorizado **vigente y activo**, y la deuda de **toda** la cuenta más la
  compra con su interés sin pasar el límite (`ReglasLimiteCredito`). `LimiteCredito` null = no se controla.
- La deuda se calcula siempre de las cuotas menos las imputaciones: nunca se guarda un saldo.
- **Bloqueo de la cuenta**: todo lo que agrega deuda, o depende de que no haya, toma la cuenta
  (`IClienteCuentaCorrienteRepository.BloquearAsync`) **antes** de mirar la deuda y dentro de la transacción. La cuenta
  va siempre primera, antes que el cliente y que el número, y el stock va último. Al revés, una venta y una modificación del cliente se
  traban entre sí (deadlock). Lo prueban `BloqueoCuentaCorrienteTests` y `VentaCuentaCorrienteTests`.
- **Con una cuenta tomada, las filas se bloquean y se dan de baja de a una, por `Id`.** Un `UPDATE` que las busque por otra columna
  (`ClienteId`) recorre la tabla cuando es chica y espera filas ajenas: dos bajas de clientes distintos se trababan entre sí. Es la
  excepción a no consultar dentro de un `foreach` (§6): son dos o tres filas.
- Las cuotas las arma solo `CalendarioCuotas`: los centavos van en la última, y cada vencimiento se cuenta desde la fecha de la factura
  (no desde la cuota anterior: un 31 se correría al 28 para siempre).
- Todo cambio de `LimiteCredito` agrega su fila en `ClienteCuentaCorrienteLimiteCambio`, en el mismo guardado
  (`ClienteCuentaCorrienteRepository.UpdateAsync`, el único lugar que lo modifica). Es de solo inserción. El alta no agrega fila: el
  límite inicial es el `LimiteAnterior` del primer cambio.
- **Pendiente, el esquema ya está** (parte 4b de la Etapa 2 en `HOJA_DE_RUTA.md`): `AutorizacionVenta` es el código de un solo uso de un
  gerente. Solo habilita una decisión comercial (superar el límite, dar un descuento): nunca vender sin stock, cambiar fecha o número, ni
  saltear un dato de ARCA. No se edita ni se borra, se anula.

### Invariantes de listas de precio

- El precio se guarda **sin IVA** y por unidad base del artículo.
- Un cliente puede tener varias listas. Al facturar se elige una de las suyas; si tiene una sola, se usa esa. Con varias y
  ninguna elegida se rechaza: la API nunca elige en silencio.
- Cliente sin lista, o artículo que no está en la lista elegida: se usa la lista general predeterminada. Si tampoco está
  ahí, el artículo no se vende.
- Hay una sola predeterminada vigente **por moneda** y siempre está activa: lo garantizan `UX_ListaPrecio_Moneda_Predeterminada`
  y `CK_ListaPrecio_PredeterminadaActiva`. Marcar otra le saca la marca a la anterior en la misma transacción.
- Qué precio paga un cliente lo decide **solo** `ResolvedorPrecios` (`BizListaPrecio`): Facturación lo tiene que usar, no
  repetir la búsqueda. Ahí mismo se sumaría a futuro una predeterminada por sucursal.
- La moneda de una lista no cambia después del alta. Los precios se editan por lote, todo o nada, cada uno con su
  `RowVersion` y sin tocar la cabecera.

### Invariantes de la factura

- Todos los importes salen de `CalculadoraFactura` (`BizFacturacion/Domain`): el IVA se calcula sobre el total de cada alícuota y los
  centavos se reparten entre los renglones. Nunca calcules IVA renglón por renglón ni en otro lado.
- El importe de un pago viene **sin** el interés y se guarda **con** el interés, y lo financiado en cuenta corriente igual. Los dos juntos
  suman el total justo o se rechaza.
- La misma `ClaveEmision` emite una sola factura (`UX_Comprobante_ClaveEmision`); el pedido repetido devuelve la ya emitida.
- Un cliente consumidor final (`Cliente.EsConsumidorFinal`) es de categoría `CF` y **nunca** tiene cuenta corriente ni es
  autorizado. Su CUIT es el de la empresa, se repite solo entre ellos y a ARCA no se informa nunca (`ReglasFactura.ResolverReceptor`).
- Puede haber varios: `Sucursal.ClienteConsumidorFinalId` dice cuál usa cada una, propio o compartido. Una venta sin cliente va a ese,
  y el de otra sucursal se rechaza. Mientras una sucursal vigente lo use, no se da de baja, ni se desactiva, ni se desmarca.
- La letra sale de `CategoriaIVA.LetraFactura`, nunca de un `switch` por categoría. La factura congela la categoría del cliente
  (`Comprobante.ReceptorCategoriaIVAId`): para mostrarla se lee esa, no la del cliente.
- Exento o no gravado lleva siempre la alícuota de 0 %.
- El interés va en su propio renglón, nunca dentro del precio del artículo. Qué es cada renglón lo dice
  `ComprobanteDetalle.TipoRenglon` (`A` artículo, `I` interés, `C` otro concepto), nunca su descripción.
- Por ahora solo pesos y sin cheque.

### Catálogos de sistema — solo por script

- Un **catálogo de sistema** es uno cuyos valores lee el código o una regla: hoy las monedas, las categorías y
  alícuotas de IVA, los tipos de movimiento de envase (su `Impacto` `S`/`R`), los tipos de ajuste de stock (el grupo
  `AJUSTES_STOCK`), las condiciones de venta, los medios de pago y los tipos de tributo. Cambiarle un
  valor cambia el stock, las deudas o los comprobantes en silencio, y ningún permiso protege de eso (el administrador lo
  tiene igual).
- **Nunca tienen ABM ni endpoints de escritura**: se cargan y se cambian solo con un script versionado en `DataBase/`,
  igual que `Permiso` y `Opcion`. La API solo los lee (con token, sin permiso). Única excepción, decidida por el usuario:
  `CondicionVenta.DescuentoPorcentaje`, que cambia seguido y se edita con `FINANCIACION_MODIFICAR`.
- Los **catálogos de negocio** (localidades, que ya tiene ABM, tipos de artículo, unidades de medida y los que vengan, como bancos) sí
  pueden tener ABM, y su escritura pide `CATALOGOS_ALTA` / `CATALOGOS_MODIFICAR` / `CATALOGOS_BAJA` (ya sembrados).
- **Sucursal** no es un catálogo más: su prefijo numera documentos. Tiene ABM con permisos propios (`SUCURSALES_*`), el
  prefijo no cambia desde que emitió el primer documento y no se da de baja con stock.
- **PuntoVenta** tampoco: es el número de ARCA que numera los comprobantes fiscales. Usa los permisos `SUCURSALES_*`, su
  número no se repite nunca y no cambia desde que numeró. Cada sucursal dice cuál usa, y varias pueden compartirlo.
- **MarcaTarjeta** y **PlanFinanciacion** tienen ABM con permisos propios (`FINANCIACION_*`). Plan propio (sin marca) hay uno
  solo por cantidad de cuotas. De un plan solo cambian la descripción y si está activo: las ventas apuntan al plan, así que
  otro interés es otro plan. Nunca agregues la modificación del coeficiente ni de las cuotas.
- Antes de armar el ABM de un catálogo, verificá que el código no dependa de sus valores. Si depende, es de sistema.

## 3. Comandos

Desde la raíz del repo (`MIGASOFT_API/`):

```powershell
dotnet build Source/MIGASOFT_API/MIGASOFT_API.slnx
dotnet run   --project Source/ApiWeb/ApiWeb/ApiWeb.csproj
dotnet format style Source/MIGASOFT_API/MIGASOFT_API.slnx            # corrige el estilo
dotnet format style Source/MIGASOFT_API/MIGASOFT_API.slnx --verify-no-changes
```

- Scaffold DB-first (regenera `AppDbContext` y `Generated/Entities`): el comando exacto está en
  `Documentacion/DbFirst_Scaffold.txt`.
- SDK .NET 10 o posterior (verificado con 10.0.402 y 11.0.101); el código compila a `net10.0`. `global.json` **no** fija el SDK: solo activa Microsoft.Testing.Platform
  para `dotnet test` (xUnit v3 lo exige en .NET 10). No le agregues una sección `sdk`.
- La salida de compilación va a `bin/` en la raíz vía `root.marker`: no la muevas ni la versiones.
- Swagger solo en Development: `https://localhost:7137/swagger`. Para probar un endpoint: login en `POST MIGASOFT/sesiones`,
  copiar el `accessToken`, botón **Authorize** y pegarlo (sin la palabra `Bearer`). Lo arma `SwaggerExtensions`: el
  documento exige el token en toda la API y lo anula (`security: []`) solo en las acciones `[AllowAnonymous]`.
- **Comandos de consola** (en el servidor, con el mismo ejecutable; no levantan el web server, ver `ApiWeb/Consola`):
  `ApiWeb crear-admin <usuario> <nombre> <apellido>` crea el primer administrador (solo si no hay ninguno activo) y
  `ApiWeb resetear-clave <usuario>` es la recuperación cuando nadie puede entrar. Los dos imprimen la clave temporal
  una sola vez (nunca al log). Salida: 0 bien, 1 error de negocio, 2 uso incorrecto. Con `dotnet run`, los argumentos
  van después de `--`.

**Tests** (ver §7 y `Documentacion/Tests/`). La forma simple: doble clic en `Source/Tests/CorrerTests.cmd`, o
`Source\Tests\CorrerTests unidad|arquitectura|integracion|<texto>`. También desde el Explorador de pruebas de Visual Studio, o:

```powershell
dotnet test --solution Source/MIGASOFT_API/MIGASOFT_API.slnx                                  # todos
dotnet test --project Source/Tests/TestsUnidad/TestsUnidad.csproj                              # un proyecto
dotnet test --project Source/Tests/TestsIntegracion/TestsIntegracion.csproj --filter-class "*BajaCuentaCorrienteTests"
dotnet test --project Source/Tests/TestsIntegracion/TestsIntegracion.csproj --filter-method "*Cuenta_con_deuda_pendiente_devuelve_422"
```

| Proyecto | Qué prueba | Con qué |
|---|---|---|
| `TestsArquitectura` | Las reglas de dependencias del §1 y §4 sobre los ensamblados compilados | Reflexión + ArchUnitNET |
| `TestsUnidad` | Reglas de `Domain` y ramas de los casos de uso, con los puertos reemplazados | NSubstitute |
| `TestsIntegracion` | La API real en memoria (DI, FluentValidation, middleware, EF, SQL) | `WebApplicationFactory` + Respawn |

- Base de integración: **`MIGASOFT_Tests`** en el mismo SQL Server de desarrollo. Se crea sola con los scripts de
  `DataBase/Tablas` y se recrea cuando un script cambia (guarda una huella). Respawn la vacía antes de cada test,
  menos las tablas que los scripts cargan con semillas.
- Connection string: `ConnectionStrings:Tests` (user-secrets de ApiWeb o variable `ConnectionStrings__Tests`); si no está,
  la `DefaultConnection` con la base `<base>_Tests`. **Solo acepta bases que terminen en `_Tests`**: los tests borran datos.
- Los tests de integración no corren en paralelo (comparten la base). Asserts con Shouldly.
- `TestsIntegracion/Contrato` guarda una foto del `swagger.json` (`ContratoApi.aprobado.json`). Si cambiás un request, un DTO
  o una ruta a propósito, aprobá la foto nueva (reemplazá el `.aprobado.json` por el `.recibido.json`) y avisá: la UI se rompe en silencio.
- No uses `Verify` (pide licencia paga para compilar) ni Testcontainers (no hay Docker).

## 4. Arquitectura — Clean Architecture

```
ApiWeb (presentación + composition root) → Business (dominio + aplicación) ← DataClass (infraestructura)
```

| Capa | Proyectos | Contiene |
|---|---|---|
| **Dominio + aplicación** | `Business/Biz<Área>` | `Entities`, `Domain` (reglas puras y constantes, sin I/O), `UseCases`, `Commands` (entrada de un caso de uso de escritura que combina varias entidades), `Interfaces` (**solo** interfaces: los puertos; sus tipos de entrada o salida van en `Commands`, `QueryResults` o `Domain`), `QueryResults` (resultados de consultas) |
| **Núcleo compartido** | `Business/BizCore` | `Results` (`Result`, `AppError`, `ErrorType`, `Errors`), `Validations` (p. ej. `Cuit`), puertos genéricos |
| **Infraestructura** | `DataClass/DC<Área>` | `Repository` — implementa los puertos de persistencia |
| **Persistencia** | `DataClass/DCCore` | `Persistence/Generated` (`AppDbContext` + entidades scaffoldeadas), `Persistence/Guardado` (`SaveChanges` que traduce los choques de versión y de índices únicos a errores: usalo en vez de repetir el `catch`) y `Transactions/UnitOfWork`. De `Business` solo referencia `BizCore` |
| **Presentación** | `ApiWeb` | `Controllers/<Área>`, `Contracts/<Área>` (requests y DTO de salida), `Presenters/<Área>`, `Validators/<Área>`, `Responses` (`ApiResponse<T>`, `ApiError`), `Extensions`, `Middleware`, `Time`, `Autenticacion` (hash de claves y tokens: dependen de ASP.NET) |

**Puertos genéricos** (`BizCore/Interfaces`) — usalos antes de crear uno por módulo:

| Puerto | Para |
|---|---|
| `IReadOnlyRepository<T, TKey>` | `GetByIdAsync` → `Result<T>`, `GetAllAsync` |
| `IGenericRepository<T>` | `AddAsync` / `UpdateAsync` → `Result<T>` |
| `IGenericBrowseRepository<T>` | `BrowseAsync(texto, límite)` |
| `IPresenter<TIn, TOut>` | Puerto de salida: `QueryResult` → DTO. Lo implementa `ApiWeb/Presenters` |
| `IUnitOfWork` | `ExecuteInTransactionAsync<TResult>` (`TResult : Result`, con valor o sin él): ejecuta una operación de forma atómica. Commit si devuelve `Success`; rollback si devuelve `Failure` o lanza una excepción. Lo implementa `DCCore/Transactions/UnitOfWork` |

Un repositorio implementa solo los puertos que necesita y se registra una vez, exponiendo cada puerto con
`sp.GetRequiredService<XRepository>()` (ver `EnvaseRepository` en `Program.cs`). Un puerto específico de módulo
(`Biz<Área>/Interfaces`) solo existe cuando la operación no encaja en uno genérico (p. ej. `IEnvaseKardexRepository`).

**Flujos:**
- **Escritura**: `Controller` → (validación automática de FluentValidation) → `UseCase` → puerto → `Repository`.
- **Lectura con transformación**: `Repository` → `QueryResult` → `UseCase` → `Presenter` → `DTO` → `ApiResponse<T>`.
  Para **un solo objeto** el presenter es una función estática pura que usa el controller:
  `resultado.ToActionResult(ClienteDetallePresenter.Present, "mensaje")`. `IPresenter` es para listas que presenta el caso de uso.

### Módulos

| Módulo | Qué posee |
|---|---|
| `BizCatalogos` | Catálogos transversales: Moneda, Sucursal, PuntoVenta, Provincia, Localidad |
| `BizClientes` | Ficha del cliente: Cliente, ClienteDireccion, ClienteContacto y sus tipos |
| `BizDocumentos` | La identidad y la numeración de todo documento: Documento (cabecera común), TipoComprobante, TipoComprobanteGrupo, SecuenciaObjeto, SecuenciaNumerica |
| `BizArticulos` | Articulo, ArticuloCodigo, ArticuloTipo, UnidadMedida, y el stock general: ArticuloStock, ArticuloKardex |
| `BizImpuestos` | AlicuotaIVA, CategoriaIVA, TipoTributo |
| `BizListaPrecio` | ListaPrecio, ListaPrecioDetalle, ClienteListaPrecio |
| `BizEnvases` | Envase, EnvaseStock, EnvaseKardex, EnvaseKardexTipoMov, ClienteEnvaseSaldo |
| `BizFacturacion` | El comprobante de clientes y **cómo se cobra**: Comprobante, ComprobanteDetalle, ComprobanteCAE, ComprobanteMedioPago, TipoMedioPago, MarcaTarjeta, PlanFinanciacion, CondicionVenta |
| `BizCuentasCorrientes` | La deuda: ClienteCuentaCorriente, ClienteCuentaCorrienteAutorizado, ComprobanteVencimiento, Imputacion, TasaMora |
| `BizTesoreria` | El instrumento físico y su recorrido: Banco, Cheque, ChequeKardex, ChequeKardexTipoMov |
| `BizSeguridad` | Usuarios y accesos: Usuario, Grupo, UsuarioGrupo, Permiso, GrupoPermiso, UsuarioPermiso, Opcion, UsuarioSesion, UsuarioEventoSeguridad |

**Criterio de pertenencia:** una entidad va al módulo dueño de su ciclo de vida, no al de la tabla a la que apunta.
Prueba: un cheque existe aunque no haya comprobante (Tesorería); un `ComprobanteMedioPago` no existe sin
comprobante (Facturación).

**Dependencias entre módulos `Biz`:** están permitidas, pero **siempre en un solo sentido**: nunca un ciclo.
Hoy existen: `BizArticulos` → `BizDocumentos` (ajustes y transferencias emiten documentos) y `BizImpuestos`;
`BizClientes` → `BizCuentasCorrientes` (el alta de cliente crea su cuenta corriente) y `BizImpuestos`; `BizFacturacion` →
`BizArticulos`, `BizCuentasCorrientes`, `BizDocumentos`, `BizImpuestos` y `BizListaPrecio` (la venta numera, mueve stock, busca
precios y carga la deuda). Por eso `BizCuentasCorrientes` **nunca** referencia `BizClientes` ni `BizFacturacion`: conoce al cliente y al
comprobante solo por su `Id`.
Antes de agregar una referencia nueva entre módulos, verificá que no cierre un ciclo.

**Documentos (supertipo/subtipo):** `Documento` es la cabecera común de todo documento (tipo, serie, sucursal, punto
de venta o prefijo, número, fecha, origen, anulación). Cada familia lo extiende con su tabla hija 1 a 1, que comparte el
mismo `Id`: `Comprobante` (clientes) hoy; `MovimientoStock` y `ComprobanteProveedor` cuando tengan datos propios. Un
documento de stock sin datos propios es un `Documento` sin hija; lo distingue el grupo de su tipo. Kardex, caja y
asientos apuntan a `Documento` con **una sola FK**. La anulación es de la cabecera: en EF, `Comprobante.IdNavigation.Anulado`.
`BizDocumentos` es un módulo base: Facturación, Artículos y los que vengan dependen de él, y él no referencia a
ningún otro `Biz`. Facturación → Artículos (el detalle referencia artículos y la venta mueve stock), nunca al revés.

**Numeración interna:** el prefijo es de la sucursal (`Sucursal.Prefijo`, único y sin reutilizar aunque se dé de baja),
compartido por todos sus tipos de documento, y cada tipo tiene su propio contador. La identidad de un documento
(tipo + punto de venta o prefijo + año + número) es única para siempre. `Documento.Anio` copia el de la serie: 0 si el
objeto no corta por año (`MOVIMIENTO_STOCK`), y el año del documento si corta (así el contador puede volver a 1 cada año).
Nadie crea series a mano: `EmisorDocumentos` (`BizDocumentos`) busca o crea la serie, toma el número con un `UPDATE`
atómico y guarda el `Documento`, dentro de la transacción del caso de uso que emite (si se deshace, el número no se pierde).
El bloqueo es de una sola fila: solo esperan dos emisiones de la misma serie (en la interna, nunca dos sucursales). Si el número tomado
ya existe (contador desincronizado), devuelve `DOC_NUMERO_EN_USO` (409) y el que emite deshace todo: el número nunca se
saltea solo.

**Numeración fiscal** (facturas y notas, objeto `COMPROBANTE`): la emite el mismo `EmisorDocumentos`, con un contador por
punto de venta y tipo, común a todas las sucursales y sin corte por año. ARCA no admite huecos ni fechas que vuelvan
atrás, así que con el contador bloqueado se compara con el último documento grabado: si el número no es el siguiente →
`DOC_NUMERACION_DESINCRONIZADA` (409); si la fecha es anterior → `DOC_FECHA_ANTERIOR`. Una fecha
futura también se rechaza (`DOC_FECHA_FUTURA`): trabaría la serie hasta ese día. Nunca aflojes esa comparación ni
"arregles" el contador desde el código. Reglas para no romperla:
- Un número se toma siempre dentro de una transacción (si no, `TomarNumeroAsync` lanza), y esa transacción es corta: las
  sucursales que comparten punto de venta se esperan. Nada de llamadas externas adentro.
- La emisión comparte la fila de `PuntoVenta` hasta el commit (`REPEATABLEREAD`) y cambiarle el número la toma exclusiva
  (`XLOCK`). La base usa `READ_COMMITTED_SNAPSHOT`: una lectura común, o un `UPDLOCK`, no espera a la emisión en curso.
- **Una factura emitida nunca se anula ni se borra: se corrige con una nota de crédito**, tenga CAE o no.

**Stock general:** todo lo que mueve mercadería pasa por `RegistradorStock` (`BizArticulos`), dentro de la transacción
de quien lo llama: escribe el kardex y actualiza `ArticuloStock` (crea la fila si suma y no existe; si resta, solo con
stock suficiente → `ART_STOCK_INSUFICIENTE`). Las reglas de cada origen (qué artículos se pueden mover) las valida el
caso de uso que lo llama. A mano solo se cargan los tipos del grupo `AJUSTES_STOCK`.

**Transferencias** (`AddTransferenciaStockUseCase`, `POST MIGASOFT/transferencias-stock`): en una transacción emite el
`TRS` en el origen y el `TRE` en el destino (cada uno con la serie y el prefijo de su sucursal, y el `TRE` con
`DocumentoOrigenId` = el `TRS`), y después mueve el stock. Son inmediatas: no hay mercadería en tránsito. Regla de
bloqueo: **toda operación que mueve stock de varias sucursales lo hace en orden de `SucursalId`** (y dentro de cada una,
en orden de `ArticuloId`), nunca de origen a destino. Si no, una 1→2 y una 2→1 simultáneas se esperan una a la otra y
SQL Server mata una (deadlock, error 1205 → 500). Lo prueban los tests de `ConcurrenciaStockTests`.

**Seguridad** (`BizSeguridad`, terminada; falta solo el MFA, ver §9):
- **Usuario**: el `Id` 1 es `SISTEMA` (`UsuarioSistema.Id`), autor de las semillas y de los comandos de consola;
  nunca tiene clave ni inicia sesión.
  `NombreUsuario` es único entre todas las filas: el de un usuario dado de baja no se reutiliza. Un administrador puede
  renombrarlo (queda en la bitácora y el nombre viejo queda libre). De la clave solo se guarda el hash
  (PBKDF2 vía `IHasherClaves`). Qué clave se acepta lo decide solo `PoliticaClave`: 10 a 128 caracteres, sin reglas de
  combinación ni vencimiento, y sin contener el nombre de usuario.
  `SecurityStamp` cambia con todo evento de seguridad (clave, baja, cierre de sesiones) e invalida los tokens ya emitidos.
- **Auditoría**: `CreateUserId`, `UpdatedUserId`, `DeletedUserId` y `AnuladoUserId` tienen FK a `Usuario` en todas las
  tablas. Una tabla nueva con columnas de auditoría lleva las mismas FK.
- **Permisos**: `Permiso` es lo que controla la API. Permiso efectivo = los de sus grupos activos + los que se le
  permiten a él − los que se le deniegan a él (el denegar individual gana). La única definición es
  `ReglasPermisos.EsEfectivo`: no la repitas en SQL. El grupo `ADMINISTRADORES` recibe todo permiso nuevo en la semilla
  de `GrupoPermiso`.
- **Último administrador** (`GuardiaAdministradores`): un cambio no puede dejar sin usuarios activos con
  `USUARIOS_ADMINISTRAR` a un sistema que tenía alguno. **Toda escritura de seguridad que cambie accesos, estado o
  sesiones de un usuario toma el bloqueo `IBloqueoSeguridad` (sp_getapplock) dentro de su transacción, antes de leer**,
  y la guardia mira antes y después de escribir. Sin el bloqueo, dos administradores que se desactivan a la vez dejan el
  sistema sin ninguno (lo prueba `ConcurrenciaSeguridadTests`). La excepción son el login, la renovación y el logout:
  no lo toman (pondrían en fila todos los ingresos) y no cambian quién es administrador. Su concurrencia se resuelve con
  `UPDATE` atómicos (`SesionRepository.RegistrarIngresoFallidoAsync` y `RotarAsync`).
- **Lo que verifica una clave escribe condicionado al `SecurityStamp` leído.** El login y el cambio de clave leen al
  usuario, verifican la clave (lento a propósito) y recién después escriben: si en el medio otra operación cambió el
  stamp (reseteo, cambio de clave, cierre de sesiones, desactivación), la escritura no se aplica
  (`RegistrarIngresoAsync` también exige que no haya quedado bloqueado; el login rechazado así deja `LOGIN_RECHAZADO` en la
  bitácora, fuera de la transacción). Si no, un login con la clave vieja sobrevive al
  cambio de clave, o un cambio de clave pisa un reseteo. Lo prueba `CarrerasSeguridadTests`, que detiene el request en
  la verificación con `HasherConPausa` (el hasher de `ApiFactory`).
- **ABM**: nadie se desactiva ni se da de baja a sí mismo (`SEG_AUTOBAJA`); `SISTEMA` no se modifica
  (`SEG_USUARIO_SISTEMA`); un grupo con usuarios no se da de baja (`SEG_GRUPO_CON_USUARIOS`); el código de
  grupo no cambia después del alta. Desactivar o dar de baja a un usuario regenera su `SecurityStamp` y revoca sus
  sesiones.
- **Menú**: `Opcion` es el árbol del menú. Ocultar una opción es UX, no seguridad: la opción pide un permiso para
  mostrarse y la API controla ese mismo permiso. `Codigo` es la clave que la UI traduce a una pantalla registrada en
  código: nunca un path de DLL ni un nombre de clase. `Permiso` y `Opcion` solo se cargan por script.
  `GET MIGASOFT/usuarios/actual/menu` (`GetMenuUseCase`, solo token; con clave temporal 403 como todo) devuelve el árbol
  que ve el usuario. La única definición de qué se ve es `ReglasMenu.Visibles`: una opción con permiso se ve si está en
  los permisos efectivos de la sesión; una carpeta (`PermisoId` NULL) si le queda alguna hija visible; lo que cuelga de
  una opción que no se ve (sin permiso, inactiva o dada de baja) tampoco; cada nivel por `Orden` y `Codigo`. Los
  permisos salen de `SesionActual`: quitar uno lo saca del menú en el próximo pedido.
- **Login** (`AddSesionUseCase`, `POST MIGASOFT/sesiones`): usuario inexistente, clave incorrecta, sin clave e inactivo
  responden lo mismo (`SEG_CREDENCIALES_INVALIDAS`, 401); con un nombre inexistente igual se hashea, para tardar lo mismo.
  Tras `IntentosFallidosMaximos` fallos queda bloqueado `MinutosBloqueo` (`SEG_USUARIO_BLOQUEADO`, dice cuánto falta);
  bloqueado no se verifica la clave. Los intentos contra `SISTEMA` quedan en la bitácora pero no tocan su fila.
  Los valores están en la sección `Autenticacion` del appsettings
  (`OpcionesAutenticacion`), igual que el límite de logins por minuto por IP (429 `SEG_DEMASIADOS_INTENTOS`). Las
  renovaciones y el cambio de clave comparten ese mismo límite (política `ingreso`). Una IPv6 cuenta por su bloque /64.
- **Proxy inverso** (`ProxiesExtensions`, `app.UseForwardedHeaders()` primero en el pipeline): la IP del cliente (límite
  de logins y bitácora) sale de `X-Forwarded-For` **solo** si la conexión viene de un proxy de confianza: loopback o
  los de `Proxies:Confiables` (IPs o CIDR; un valor inválido no deja arrancar). Un header de cualquier otro origen se
  ignora: si no, bastaría mandarlo para saltear el límite. En un servidor detrás de un proxy en otra máquina hay que
  cargar su IP (`Proxies__Confiables__0`, con índice: un valor suelto no deja arrancar); si no, todos los clientes
  comparten la IP del proxy y su límite. Se toma un solo salto (`ForwardLimit` 1): con dos proxies encadenados (CDN y
  nginx) quedaría la IP del primero; en ese caso hay que subir `ForwardLimit` y cargar los dos como confiables.
- Si la base no responde al validar el token, la API responde 500 `GEN_INESPERADO`, no 401: JwtBearer relanza la
  excepción porque no hay `OnAuthenticationFailed`. No agregues ese evento sin distinguir la caída de un token inválido.
- **Topes de cada request** (`LimitesExtensions`, sección `Limites`; un valor en cero no deja arrancar): un body de más de
  `BytesPorRequest` (1 MB) responde 413 `GEN_SOLICITUD_DEMASIADO_GRANDE` (sin leerse si trae Content-Length), y uno que tarda más de
  `SegundosPorRequest` (30) se cancela, junto con su consulta SQL, con 504 `GEN_TIEMPO_AGOTADO` (aunque SqlClient avise la
  cancelación con `SqlException`: `LimitesExtensions` la traduce). Con un debugger adjunto
  el timeout no corre (así lo hace ASP.NET Core). Si Kestrel o IIS cortan la lectura del body (`BadHttpRequestException`),
  `ExceptionHandlingMiddleware` responde el error del pedido, no 500. Todo texto de un request lleva un largo máximo en
  su validador (`MaximumLength`, `Length` o un `Matches` acotado): lo exige `TestsArquitectura/TopesDeEntradaTests`.
  Toda lista de objetos rechaza las filas nulas con `RuleForEach(...).NotNull()` (el JSON las admite y `SetValidator` y
  `ChildRules` se las saltean, así que terminaban en 500): lo exige `TestsArquitectura/FilasNulasTests`.
- **Encabezados** (`EncabezadosSeguridadExtensions`, después de `UseForwardedHeaders`): toda respuesta lleva `nosniff`,
  `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `Cache-Control: no-store` (llevan tokens y datos de clientes)
  y una CSP que no permite nada (menos `/swagger`, que necesita sus scripts). HSTS fuera de Development. Kestrel no
  manda el header `Server`.
- **Health check**: `GET /health` (`SaludExtensions`), anónimo, para el monitoreo: 200 `Healthy` si llega a la base y
  503 `Unhealthy` si no, sin ningún detalle. El detalle de la falla queda en el log.
- **Logs**: nunca se loguea un body, un header ni un query string (el middleware de errores loguea método y ruta). Lo
  prueba `EndurecimientoTests.Ni_las_claves_ni_los_tokens_ni_la_conexion_quedan_en_el_log`, que lee el log de los tests.
- **Sesiones**: el token de acceso (JWT) solo lleva usuario, sesión (`FamiliaId`) y `SecurityStamp`: **los permisos no
  van en el token**. Cada request con token pasa por `ValidarSesionUseCase`, una consulta que confirma sesión abierta y
  sin vencer, usuario activo y stamp igual, y trae los permisos (`SesionActual`). Por eso un cambio en la base corta o
  cambia el acceso al instante. La sesión dura `HorasSesion` desde el login: renovar no estira ese tope. El refresh
  token se guarda como hash SHA-256 (`UsuarioSesion`) y rota en cada renovación (`AddRenovacionSesionUseCase`,
  `POST MIGASOFT/sesiones/renovaciones`). La rotación es **estricta, sin ventana de gracia** (decisión del usuario): si
  llega uno ya rotado, aunque sea un reintento del cliente legítimo o dos renovaciones a la vez, se revoca toda la
  familia (`REUSO`, evento `REUSO_TOKEN`) y hay que volver a iniciar sesión. El logout (`DELETE MIGASOFT/sesiones/actual`)
  revoca solo la sesión del token; las otras del usuario siguen abiertas. Los eventos de seguridad van a `UsuarioEventoSeguridad` (insert-only); un login
  fallido con un nombre inexistente no guarda el nombre tipeado (suele ser una clave escrita en el campo equivocado).
- **Claves**: el usuario cambia la suya con `PUT MIGASOFT/usuarios/actual/clave` (`UpdateClaveUseCase`): pide la actual
  (incorrecta → 422 `SEG_CLAVE_ACTUAL_INCORRECTA`, cuenta como intento fallido y puede bloquear) y la nueva no puede ser
  igual. Cierra las otras sesiones y devuelve un token nuevo para esta (el stamp cambió). Un administrador la resetea con
  `POST MIGASOFT/usuarios/{id}/reseteos-clave`: la API genera una temporal (`GeneradorClaveTemporal`), la devuelve una
  sola vez, pone `DebeCambiarClave`, desbloquea y cierra todas sus sesiones. `DELETE MIGASOFT/usuarios/{id}/sesiones`
  cierra todas las sesiones sin tocar la clave. Nunca se loguea una clave, ni temporal.
- **Consola** (`ComandosConsola`): `crear-admin` (`AddAdministradorInicialUseCase`) da de alta al primer administrador
  en `ADMINISTRADORES` con una temporal, bajo el bloqueo de seguridad; si ya hay uno activo responde
  `SEG_ADMINISTRADOR_EXISTENTE`, y si el grupo no le da `USUARIOS_ADMINISTRAR` se deshace
  (`SEG_GRUPO_ADMINISTRADORES_NO_DISPONIBLE`). `resetear-clave` (`AddReseteoClaveConsolaUseCase`) hace el mismo reseteo
  que un administrador y funciona siempre. El autor es `SISTEMA` y el `Detalle` de la bitácora dice qué usuario de
  Windows lo corrió y en qué máquina (`OrigenConsola`). La frontera de confianza es el acceso al servidor.
- **Autorización**: todo endpoint exige token (política por defecto en `AutenticacionExtensions`: uno nuevo sin
  atributos nace cerrado). `[AllowAnonymous]` solo en el login y la renovación (y `GET /health`, fuera de los controllers). Cada acción declara qué exige:
  `[RequierePermiso(CodigosPermiso.X)]` (token y el permiso, 403 `SEG_SIN_PERMISO`, leído de `SesionActual`: quitar un
  permiso corta al instante) o `[Authorize]` solo token (lo propio del usuario y los catálogos de solo lectura, que
  llenan los combos de cualquier pantalla). Permisos por módulo: `VER`/`ALTA`/`MODIFICAR`/`BAJA`; todo Seguridad pide
  `USUARIOS_ADMINISTRAR`. La tabla acción → permiso está en `TestsArquitectura/AutorizacionEndpointsTests`: un
  endpoint nuevo se agrega ahí. Con clave temporal (`DebeCambiarClave`), el filtro global
  `RestriccionClaveTemporalFilter` responde 403 `SEG_DEBE_CAMBIAR_CLAVE` a todo lo que no tenga
  `[PermitidoConClaveTemporal]` (ver y cerrar la sesión, cambiar la clave); las acciones anónimas no se restringen.

## 5. Convenciones

- **Errores con `Result`, no con excepciones.** Casos de uso y repositorios devuelven `Result` / `Result<T>` con
  un `AppError` del catálogo (ver §5.1). El controller hace `resultado.ToActionResult("mensaje")`.
- **Excepciones**: solo para lo inesperado. `ExceptionHandlingMiddleware` las loguea y responde 500 con `ApiResponse`.
  Si el cliente cortó el pedido (`RequestAborted`), cualquier excepción que suba es la cancelación o lo que SqlClient y
  EF hacen de ella: se loguea como `Information` ("Pedido cortado por el cliente") y no se arma respuesta.
- **Respuesta**: toda acción devuelve `ApiResponse<T>`, normalmente vía `ToActionResult`.
- **Controladores**: `[ApiController]` + `[Route("MIGASOFT/<recurso>")]` con el recurso escrito a mano (no `[controller]`).
  Reciben `CancellationToken` y solo orquestan: sin lógica. Cada acción lleva un `/// <summary>` en español (es lo que
  muestra Swagger) y `<param>` para los parámetros que no son obvios.
- **Estándar de endpoints (REST)** — lo hace cumplir `TestsArquitectura/EstandarEndpointsTests`:

  | Operación | Ruta | `Name` (operationId) | Respuesta OK |
  |---|---|---|---|
  | Traer uno | `GET MIGASOFT/envases/{id:int}` | `GetEnvase` | 200 |
  | Listar | `GET MIGASOFT/envases` (filtros opcionales por query: `?clienteId=`) | `ListEnvases` | 200 |
  | Buscar por texto | `GET MIGASOFT/envases/buscar?q=&limite=` | `SearchEnvases` | 200 (lista vacía si no hay) |
  | Alta | `POST MIGASOFT/envases` | `AddEnvase` | **201** + header `Location` (`ToCreatedResult`) |
  | Modificación | `PUT MIGASOFT/envases/{id:int}` | `UpdateEnvase` | 200 |
  | Baja | `DELETE MIGASOFT/envases/{id:int}?rowVersion=` | `DeleteEnvase` | 200 |
  | Hijo de otro recurso | `GET MIGASOFT/clientes/{clienteId:int}/cuentas-corrientes` (ruta absoluta con `/`) | `ListCuentasCorrientesCliente` | 200 |

  - Recursos en **plural**, **minúscula** y **kebab-case** (`cuentas-corrientes`). **Sin verbos en la URL**: el verbo es el método HTTP.
  - Todo `{id}` o `{xxxId}` lleva `:int`. Un filtro opcional va por query, nunca como un `0` mágico en la ruta.
  - `Name` = `<Get|List|Search|Add|Update|Delete><Recurso>`, único y sin sufijo `Async`.
- **Requests de entrada**: `record` en `ApiWeb/Contracts/<Área>/`.
- **Validación**: FluentValidation (`AbstractValidator<T>`) en `ApiWeb/Validators/<Área>/`, registrada **a mano** en
  `Program.cs`. `AddFluentValidationAutoValidation()` la ejecuta sola sobre `[FromBody]`, y
  `InvalidModelStateResponseFactory` responde 400 con `Errors.Generales.SolicitudInvalida`.
- **Entidades Biz**: son el espejo escalar de `Persistence/Generated/Entities` — mismas propiedades, mismos tipos,
  **sin propiedades de navegación**. El repositorio traduce entre las dos.
- **Persistencia**: proyección con `Select` directo a la entidad de negocio o al `QueryResult`.
  `NotFound` solo cuando una búsqueda **por id** no devuelve nada; una búsqueda sin resultados es una lista vacía.
- **Escrituras multi-tabla**:
  - **Dentro de un repositorio** (un agregado): transacción explícita y un único `SaveChangesAsync`. Ver `EnvaseKardexRepository.RegistrarMovimientosAsync`.
  - **Entre repositorios o módulos**: el `UseCase` declara el límite con `IUnitOfWork.ExecuteInTransactionAsync`, y los
    repositorios no saben que hay una transacción. Todos comparten el mismo `AppDbContext` scoped, así que quedan adentro.
    Las lecturas de validación van **antes** de abrir la transacción. Ver `AddClienteUseCase`.
  - **Sincronizar un agregado** (PUT con el estado final: hijos con `Id` = modificar, sin `Id` = insertar, ausentes = baja lógica):
    el caso de uso valida que cada `Id` pertenezca al agregado (`ReglasCliente.ValidarPertenencia`). Si hay un índice único
    filtrado de "principal", el repositorio usa **dos** `SaveChanges` dentro de la transacción: primero desmarca y da de baja,
    después modifica e inserta. SQL valida el índice sentencia por sentencia. Ver `ClienteRepository.UpdateAsync`.
- **Concurrencia optimista (`RowVersion`)**: columna `ROWVERSION` solo en las raíces de agregado que se editan desde una
  pantalla (`Cliente`, `Envase`, `Articulo`, `ListaPrecio`, `Usuario`, `Grupo`, `Sucursal`, `PuntoVenta`, `Localidad`,
  `CondicionVenta`, `MarcaTarjeta`, `PlanFinanciacion`) y en hijos que se editan de a uno (`ListaPrecioDetalle`,
  `ClienteCuentaCorriente`, `ClienteCuentaCorrienteAutorizado`). Si un hijo con versión propia también se edita desde el
  PUT de la raíz, el request lleva la versión de cada hijo y el repositorio la compara fila por fila. Nunca en
  tablas de solo inserción (kardex, imputaciones) ni en contadores con `UPDATE` atómico (`EnvaseStock`, `ClienteEnvaseSaldo`).
  - El GET devuelve la versión y el PUT o el DELETE la reciben. Sin versión → `Errors.Generales.VersionRequerida` (400).
  - Como la fila se carga fresca en cada request, antes del `SaveChanges` asigná
    `Entry(row).Property(x => x.RowVersion).OriginalValue = versionDeLaUI`. Si no, EF nunca detecta el choque.
  - `DbUpdateConcurrencyException` → `Errors.Generales.RegistroModificado` (409). Atrapala **antes** que `DbUpdateException`.
  - `ExecuteUpdate` **no** chequea el token: poné `.Where(x => x.RowVersion == version)` y 0 filas afectadas = 409.
  - Si los hijos no tienen versión propia, toda modificación tiene que tocar la fila de la raíz (auditoría `Updated*`) en el
    **primer** `SaveChanges`. Ver `EnvaseRepository.UpdateAsync` y `ClienteRepository.UpdateAsync`/`SoftDeleteAsync`.
- **Dónde vive la lógica**: en el dominio o en el `UseCase`. Un `Repository` traduce entre persistencia y dominio — **no decide reglas**.
  Excepción acotada: un invariante que debe garantizarse bajo concurrencia (p. ej. stock no negativo) se **chequea** en el
  repositorio con un `UPDATE ... WHERE` atómico, pero el repositorio solo informa qué pasó (`ResultadoRegistroKardex`) y el
  `UseCase` decide qué error es. Ver `AddMovimientoEnvaseKardexUseCase`.
- **Casos de uso**: constructor primario, método `ExecuteAsync(..., CancellationToken)` que devuelve `Result`/`Result<T>`,
  resueltos por DI. Nunca `new` dentro de un controlador.
- **Registro de servicios**: siempre en `Program.cs`. **No hay escaneo automático de ensamblados.**
- **Tiempo**: `TimeProvider` inyectado (`ApiWeb/Time/ZonaHoraria`, zona en `appsettings.json` → `ZonaHoraria`).
  Auditoría (`*DateUtc`) con `GetUtcNow()`; fechas de negocio (`DateOnly`) con `GetLocalNow()`.
  Nunca `DateTime.Now` ni `DateTime.UtcNow`.
- **Logging**: Serilog, configurado en `appsettings.json` (`Serilog:WriteTo`). Usá `ILogger<T>` con parámetros, no concatenación.
- **Sin abstracciones duplicadas**: antes de crear una interfaz o servicio, verificá si ya existe uno equivalente.

### 5.1 Catálogo de errores

Todo error que la API devuelve a un cliente sale de **un único catálogo**: `Business/BizCore/BizCore/Results/Errors.cs`.
Es la fuente de verdad. **Nunca** armes un `AppError` suelto en un caso de uso, repositorio o controller.

**Forma de un error** — `AppError(ErrorType Type, string Code, string Message)`:

| Campo | Regla |
|---|---|
| `Code` | `<ÁREA>_<MOTIVO>` en mayúsculas, **estable**: la UI decide por el código, no por el mensaje. Nunca renombres un código existente |
| `Type` | Define el status HTTP (tabla de abajo) |
| `Message` | En español, para mostrar al usuario. Puede cambiar sin romper a nadie |

**Prefijos por área**: `GEN_` (generales), `CLI_` (Clientes), `CCT_` (Cuentas corrientes), `ENV_` (Envases), `ART_` (Artículos), `CAT_` (Catálogos), `LPR_` (Listas de precio), `DOC_` (Documentos y numeración), `FAC_` (Facturación), `SEG_` (Seguridad). Un área nueva agrega su clase anidada en
`Errors` con su prefijo (p. ej. `Errors.Tesoreria` → `TES_`).

**`ErrorType` → HTTP** (lo traduce `ApiWeb/Extensions/ResultExtensions.ToActionResult`):

| `ErrorType` | HTTP | Cuándo |
|---|---|---|
| `Validation` | 400 | La entrada está mal formada o incompleta |
| `NotFound` | 404 | Un recurso pedido **por id** no existe (una búsqueda sin resultados es lista vacía, no 404) |
| `Conflict` | 409 | Choca con el estado actual (p. ej. un código duplicado) |
| `Business` | 422 | La entrada es válida pero viola una regla de negocio (p. ej. stock negativo) |
| `Unexpected` | 500 | Lo usa el middleware para excepciones no manejadas |
| `Unauthorized` | 401 | Credenciales incorrectas, usuario bloqueado o token inválido (este último lo responde `AutenticacionExtensions`) |
| `TooManyRequests` | 429 | Superó un límite de pedidos (el rate limiting del login) |
| `Forbidden` | 403 | El token es válido pero no alcanza: falta el permiso (`SEG_SIN_PERMISO`) o la clave es temporal (`SEG_DEBE_CAMBIAR_CLAVE`) |
| `PayloadTooLarge` | 413 | El body supera `Limites:BytesPorRequest` (lo responde el pipeline) |
| `Timeout` | 504 | El request superó `Limites:SegundosPorRequest` y se canceló (lo responde el pipeline) |

**Forma de la respuesta de error** — siempre `ApiResponse<object>`:

```json
{
  "isSuccess": false,
  "message": "Stock insuficiente. No se puede realizar la operación.",
  "errors": [ { "code": "ENV_STOCK_INSUFICIENTE", "type": "Business", "message": "...", "field": null } ]
}
```

`message` es el del primer error; `errors` trae todos. `field` solo viene en errores de validación de entrada.

**Quién produce cada error:**
- **FluentValidation** (validación automática de `[FromBody]`): `InvalidModelStateResponseFactory` en `Program.cs` devuelve
  400 con un `GEN_SOLICITUD_INVALIDA` por cada campo inválido, con `field` cargado.
- **Casos de uso y repositorios**: `Result.Failure(Errors.<Área>.<Error>)`.
- **Excepciones no manejadas**: `ExceptionHandlingMiddleware` → 500 `GEN_INESPERADO`. En Development el mensaje es el de la
  excepción; fuera de Development, un mensaje genérico con el `TraceId` para buscar en el log.

**Agregar un error**: en la clase de su área dentro de `Errors.cs`; `static readonly` si el mensaje es fijo, método
(`public static AppError X(int id) => ...`) si lleva datos. Elegí el `ErrorType` con la tabla de arriba.

## 6. Estándar obligatorio para código nuevo

El repo **todavía no cumple** varias de estas. Aplicalas igual en lo nuevo: **nunca copies lo viejo.**

**Estilo — lo hace cumplir el compilador.** `.editorconfig` + `EnforceCodeStyleInBuild` en `Directory.Build.props`:
violar cualquiera de estas reglas **rompe el build**.

| Regla | Diagnóstico |
|---|---|
| Namespace de archivo (`namespace X;`), nunca de bloque | IDE0161 |
| Sin `using` sin uso | IDE0005 |
| `using` fuera del namespace | IDE0065 |
| Todo método `async` termina en `Async` (excepto acciones de controller) | IDE1006 |

`Persistence/Generated/` está exenta. Si el build falla por estilo, corré `dotnet format style` y revisá el diff.

**Criterio de diseño** — Clean Code, Clean Architecture (§4), SOLID, patrones de diseño y patrones de resiliencia, **solo
cuando aplican y son necesarios**. Se analiza caso por caso: primero el problema concreto y después, si hace falta, el
patrón. Ante la duda, la solución más simple que cumpla las reglas de este archivo.

| Herramienta | Se usa cuando | No se usa para |
|---|---|---|
| **Clean Code** | Siempre: nombres claros, métodos cortos, una responsabilidad, sin duplicar reglas de negocio | Partir en métodos o clases algo que ya se lee bien |
| **SOLID** | Una clase tiene más de un motivo para cambiar, un puerto obliga a implementar lo que no se usa, o el dominio necesita algo de afuera | Crear una interfaz con una sola implementación si no es un puerto ni hace falta para testear |
| **Patrones de diseño** | Resuelven un problema que el código ya tiene (p. ej. Strategy si un `switch` se repite en varios lugares) | Anticipar variantes que nadie pidió. Antes de sumar uno, ver si alcanza con los que ya se usan: Repository, Unit of Work, `Result`, `Notificacion`, Presenter |
| **Patrones de resiliencia** | Hay una dependencia que puede fallar o tardar (un servicio externo como ARCA, la red): tope de tiempo, reintento con espera creciente, corte de circuito. **Siempre con Polly** | Lógica en memoria o errores de negocio: no se reintentan |

- **Reintentar solo lo que se puede repetir sin efecto doble.** Una venta, un movimiento de stock o un pedido de CAE no se
  reintentan a ciegas: antes se averigua si el primer intento llegó a aplicarse.
- **Resiliencia = Polly** (v8, `ResiliencePipeline`; para HTTP, `Microsoft.Extensions.Http.Resilience`, que lo usa por dentro). Nunca un
  reintento, una espera o un corte escritos a mano. Vive en infraestructura (`DataClass`) y se registra en `Program.cs`: `Business` no
  lo conoce (lo exige `TestsArquitectura`). El handler estándar de HTTP también reintenta los POST: para lo que no se puede repetir, sacarle
  ese reintento (`DisableForUnsafeHttpMethods`).
- **Hoy no hay ninguna llamada a un servicio externo, así que el paquete todavía no está**: entra con ARCA (Etapa 4). Los topes de
  `LimitesExtensions`, el límite de ingresos y el del health check no se pasan a Polly: protegen lo que **entra** a la API y son de
  ASP.NET. Polly protege lo que **sale**.
- La base **no** tiene reintentos automáticos. `EnableRetryOnFailure` no se activa suelto: EF rechaza las transacciones que
  abre `UnitOfWork` si no corren dentro de su estrategia de ejecución.
- Si sumás un patrón o una abstracción, decí en el reporte qué problema resuelve. Si no podés nombrarlo, sobra.
- Esto no habilita refactors grandes sobre código que ya funciona (§1).

**Código limpio** — sin código muerto, comentado ni stubs; sin valores mágicos: estados, impactos y límites salen de
constantes o configuración con nombre.

**Comentarios** — **siempre en español**, cortos, explicando qué hace y por qué (no repitan el código). Clases, puertos y
métodos públicos no obvios llevan un `/// <summary>`. Esto incluye el `.editorconfig` y los `.props`.

**Prácticas .NET**
- **`CancellationToken`** de punta a punta: toda acción de controller y todo método async que toca I/O lo recibe y lo propaga hasta EF Core.
- **`record`** para contratos inmutables: requests, DTOs y `QueryResult`.
- **Nullability real**: `Nullable` está activo. Toda propiedad no nullable se declara `required` o se inicializa. **No dejes warnings CS8618 nuevos.**
- **`IOptions<T>`** para configuración tipada, en vez de `Configuration["clave"]` disperso.
- Sin estado compartido mutable en servicios singleton.

**Rendimiento**
- Ninguna consulta trae una tabla completa: `Take`/paginación, `AsNoTracking()` en lo de solo lectura, `Select` antes de materializar y nada de consultar dentro de un `foreach`.
- Async de punta a punta, sin `.Result` ni `.Wait()`.

## 7. Antes de dar algo por terminado

1. Compilá la solución y confirmá **0 errores** (incluye las reglas de estilo).
2. **No agregues warnings nuevos.** Si tocaste un archivo, dejalo con menos de los que tenía.
3. **Tests**: agregá o actualizá los tests de lo que cambiaste (§1) y corré `Source/Tests/CorrerTests.cmd` (o
   `dotnet test --solution Source/MIGASOFT_API/MIGASOFT_API.slnx`) hasta 0 errores. Una regla nueva o cambiada lleva un test
   que falle sin tu cambio: la regla pura o la rama del caso de uso en `TestsUnidad`; el efecto de punta a punta (status,
   códigos de error, lo que queda guardado) en `TestsIntegracion`. Qué test va dónde: `Documentacion/Tests/03_Como_estan_armados.md`.
4. Si tocaste un contrato (request, DTO o `ApiResponse`), avisá: la UI deserializa el JSON sin validación y un
   campo renombrado la rompe en silencio.
5. Si cambiaste el esquema, seguí la receta del §8 completa.
6. **Documentación**: si cambiaste algo que ve quien consume la API (endpoint, contrato, regla, código de error,
   autenticación), actualizá `Documentacion/API/` en el mismo cambio (ver §7.1).

### 7.1 Documentación de la API

La documentación para desarrolladores vive en `Documentacion/API/`, en archivos `.md`, en español.
**El OpenAPI generado por el código (`swagger/v1/swagger.json`) es la fuente de verdad de la referencia de endpoints**:
nunca se copia a mano a un `.md`. A mano se escribe solo lo que el OpenAPI no cuenta.

| Archivo | Sección | Se mantiene |
|---|---|---|
| `01_Introduccion.md` | Qué hace la API y la URL base de cada entorno | A mano |
| `02_Autenticacion.md` | Cómo conseguir el token y cómo enviarlo | A mano |
| `03_Convenciones.md` | Fechas, paginación, filtros, versionado y formato de errores | A mano |
| `04_Quickstart.md` | Un ejemplo de punta a punta (login y alta de un cliente) | A mano |
| `05_Referencia_de_endpoints.md` | Solo dónde está el OpenAPI y cómo leerlo | Generada desde OpenAPI, **nunca a mano** |
| `06_Codigos_de_error.md` | Tabla de códigos de negocio y su significado | A mano, espejo de `Errors.cs` |
| `07_Changelog.md` | Los cambios entre versiones | A mano, en el mismo cambio que el código |
| `Modulos/<Módulo>.md` | Conceptos, reglas y un índice corto de rutas con su permiso | A mano |

- **Formato de errores**: el estándar habitual es Problem Details (RFC 9457), pero esta API responde `ApiResponse`
  (§5.1) y la UI lo deserializa así. No migres a Problem Details sin que se pida: es un cambio de contrato.
- **Referencia**: para mejorarla, mejorá los `/// <summary>` y `<param>` de controllers, requests y DTOs (es lo que
  muestra Swagger), no un `.md`.
- **Al cambiar algo visible**: endpoint nuevo o cambiado → doc del módulo + Changelog; código de error nuevo →
  `06_Codigos_de_error.md` + Changelog; regla de negocio → doc del módulo; contrato roto → Changelog con ⚠️.
- **Changelog**: una línea por cambio en **Sin publicar**, con etiqueta (`Agregado`, `Cambiado`, `Quitado`,
  `Corregido`, `Seguridad`).
- Un módulo nuevo con endpoints lleva su `Modulos/<Módulo>.md` y su fila en `Modulos/README.md`.

**Se actualiza con el proyecto, no después.** La documentación es parte del cambio, igual que los tests: un cambio que
altera algo de la tabla de abajo no está terminado hasta que su doc lo refleja. Si al trabajar encontrás un doc que ya
no coincide con el código, corregilo en el mismo cambio y anotalo en el Changelog (`Corregido`).

| Si cambiás… | Actualizá |
|---|---|
| Un endpoint (ruta, permiso, alta o baja) | Índice de `Modulos/<Módulo>.md` + Changelog |
| Un request, DTO o `ApiResponse` | Changelog con ⚠️ (y el Quickstart si el ejemplo lo usa) |
| Una regla de negocio | Tabla de reglas de `Modulos/<Módulo>.md` |
| `Errors.cs` | `06_Codigos_de_error.md` + Changelog |
| Login, tokens, sesiones, permisos o comandos de consola | `02_Autenticacion.md` (y `Modulos/Seguridad.md`) |
| Paginación, fechas, `rowVersion`, topes o encabezados | `03_Convenciones.md` |
| Configuración necesaria para arrancar (secretos, variables) | `01_Introduccion.md` |
| Un módulo nuevo | `Modulos/<Módulo>.md` + fila en `Modulos/README.md` |

**Cómo se escriben** (el estándar que siguen los docs actuales; respetalo al agregar):

- **Para el programador que consume o mantiene la API**: explican cómo funciona y por qué, no repiten el código.
- **Lo importante primero**: cada doc arranca con un párrafo que dice qué es; después el camino feliz, y al final los
  detalles y los casos borde.
- **Tablas antes que prosa** para lo que se consulta: reglas, endpoints, códigos de error, configuración.
- **Cada regla de un módulo nombra el código de error que la hace cumplir** (tabla `Regla | Error`).
- **Un doc de módulo** tiene, en este orden: un párrafo de qué posee, `## Conceptos`, `## Reglas`, las secciones de
  flujo que haga falta (`## Cómo se…`) y `## Endpoints` (método y ruta, permiso, qué hace).
- **Los ejemplos se pueden correr**: comandos completos desde `MIGASOFT_API/`, con valores de ejemplo y la salida
  esperada. Nunca un secreto real, una clave ni un connection string de verdad.
- **Una sola fuente por dato**: si algo ya está explicado en otro doc, se enlaza con un link relativo, no se copia.
- **Solo lo que el código hace hoy.** Lo planeado se marca como tal ("todavía no tiene endpoint", "a futuro"); la
  deuda conocida se dice, no se esconde.
- Español neutro y profesional, links relativos entre docs y cada doc de la secuencia termina con `Siguiente:`.
- Antes de terminar, verificá que los links relativos no estén rotos.

## 8. Recetas

**Agregar un endpoint**, en este orden:
`Entidad` (`Biz<Área>/Entities`) → `puerto` (`Biz<Área>/Interfaces`) → `Repository` (`DC<Área>/Repository`)
→ error en `Errors.<Área>` si hace falta → `UseCase` con la lógica (`Biz<Área>/UseCases`)
→ `QueryResult` + `Presenter` (`ApiWeb/Presenters/<Área>`) + `DTO` (`ApiWeb/Contracts/<Área>`) si la lectura necesita otra forma
→ request en `ApiWeb/Contracts/<Área>`
→ `Validator` (`ApiWeb/Validators/<Área>`) → acción con `CancellationToken` que devuelve `ToActionResult(...)`
→ **registrar todo en `Program.cs`**
→ **tests**: unidad de las ramas del caso de uso + integración del endpoint + aprobar la foto del contrato
→ **documentación**: índice del doc del módulo, códigos de error nuevos y Changelog (§7.1).

**Cambiar el esquema de la base** — DB-first, no hay migraciones EF:
1. Script en `DataBase/Tablas/<Tabla>.sql` (el esquema completo, para una base nueva) y, si cambia una tabla que ya existe,
   `DataBase/Cambios/<fecha>_<tema>.sql`, que actualiza una base existente sin borrar datos, todo o nada. A la base de
   desarrollo lo aplica el usuario.
2. Regenerar con el comando de `Documentacion/DbFirst_Scaffold.txt`, **antes** de escribir el código que usa las columnas nuevas: el
   scaffold arranca `ApiWeb`, y una compilación fallida deja en `bin/` ensamblados nuevos mezclados con viejos y ya no arranca.
3. Actualizar la entidad Biz espejo (§5) y los `Select` que la usan.
4. Correr los tests: la base `MIGASOFT_Tests` se recrea sola con el script nuevo. Si una tabla nueva referencia a otra
   con `FOREIGN KEY`, el orden de creación sale de esas referencias.

**¿Tabla o letra con `CHECK`?** Para los valores fijos de una columna:
- **Tabla** si cada valor tiene datos propios (un código de ARCA, un impacto en stock, un descuento), si alguien los elige en una
  pantalla o si pueden sumarse sin tocar código. Ejemplos: `CategoriaIVA`, `TipoMedioPago`, `EnvaseKardexTipoMov`.
- **Letra con `CHECK`** si son pocos, no tienen más datos que su nombre y sumar uno obliga igual a programarlo. Ejemplos:
  `TratamientoIVA`, `TipoRenglon`. En el código van como constantes con nombre.

**Agregar un módulo `Biz<Área>`** (o `DC<Área>`): nombre en **plural** (`BizCuentasCorrientes`, no `BizCuentaCorriente`);
`Business/Biz<Área>/Biz<Área>/Biz<Área>.csproj` + `Business/Biz<Área>/Biz<Área>.slnx` + alta en
`Source/MIGASOFT_API/MIGASOFT_API.slnx` + `ProjectReference` en `Source/Tests/TestsArquitectura/TestsArquitectura.csproj`
(si no, las reglas de arquitectura no lo ven).

## 9. Trampas y deuda

### Trampas — cosas que no se ven en el código

- El connection string **no está en `appsettings.json`**: en desarrollo sale de user-secrets y en los servidores de la
  variable de entorno `ConnectionStrings__DefaultConnection`. Si falta, la API no arranca (chequeo en `Program.cs`).
  El scaffold también lo lee de user-secrets. Nunca lo vuelvas a poner en un archivo versionado.
- La clave de firma del token (`Autenticacion:ClaveFirma`, al menos 32 bytes al azar) tampoco está en el appsettings:
  user-secrets en desarrollo y la variable `Autenticacion__ClaveFirma` en los servidores. Sin ella la API no arranca.
  Cambiarla invalida todos los tokens emitidos. Los tests usan una al azar por corrida (`ApiFactory`) y un límite de
  logins alto, porque todos los requests de la suite llegan desde la misma "IP".
- En `ApiFactory`, `UseSetting` sirve para claves simples, no para pisar un elemento de un array de configuración
  (`Serilog:WriteTo:1:...`): la factory los pasa como argumentos de línea de comandos, deja el padre en `""` y Serilog
  descarta ese sink sin avisar. Para eso va `ConfigureAppConfiguration` (así se fija `logs/tests-.log` en el `bin` de los tests).
- El login escribe en la fila de `Usuario` (intentos, último ingreso, rehash): eso cambia su `RowVersion`. Un
  administrador que tenía abierta la ficha mientras ese usuario ingresaba recibe `GEN_REGISTRO_MODIFICADO` y recarga.
- `FluentValidation.AspNetCore` **sí se usa** (`AddFluentValidationAutoValidation()` en `Program.cs`): no lo saques.
- `Serilog.Sinks.File` no aparece en ningún `.cs`, pero lo usa `appsettings.json`: no lo saques.
- `System.Security.Cryptography.Pkcs` está fijado en `Directory.Packages.props` (con `CentralPackageTransitivePinningEnabled`)
  aunque nadie lo referencia: un paquete traía la 9.0.4, con vulnerabilidades (NU1903/NU1902). No lo saques.
- `Microsoft.Bcl.Cryptography` está fijado por lo mismo: `JwtBearer` traía la 10.0.2, con una denegación de servicio
  (GHSA-jhxf-6qff-p2jg). No lo saques.
- Cuando dos pedidos crean a la vez la misma serie de numeración (o la misma fila de stock), el repositorio atrapa el
  choque del índice único y usa la fila que creó el otro, pero EF igual deja el error en el log. Ese error no es una falla, y tampoco un
  reintento de resiliencia: no espera ni repite la operación, así que no va con Polly (§6).
- Las columnas de auditoría tienen FK a `Usuario`; el autor sale del token, así que siempre existe. Los tests de
  integración usan los usuarios 1 (`SISTEMA`, de la semilla), 2 y 3 (los crea `ApiFixture`). `Usuario`, `Grupo`, `Permiso`, `GrupoPermiso` y `Opcion` tienen semilla: Respawn no los vacía,
  así que los tests de `Seguridad` heredan de `PruebaSeguridad`, que borra los usuarios después del 3 y los grupos que
  no son `ADMINISTRADORES`. Ningún test modifica `ADMINISTRADORES` ni los usuarios 1 a 3.
- Los pedidos de los tests llevan token: el del usuario 2 (`Operador`, todos los permisos menos `USUARIOS_ADMINISTRAR`,
  dados como permisos individuales en cada test) o, en `Seguridad`, el de `ADMIN.TESTS`. Como para tocar usuarios hay que
  ser administrador, la guardia del último administrador solo salta cuando el único se quita el acceso a sí mismo o en
  una carrera (ver `Documentacion/Tests/03_Como_estan_armados.md`).

### Deuda — NO imites estos patrones

| Deuda | Dónde | Al tocar ese código |
|---|---|---|
| Consultas sin tope (el tracking ya está resuelto: proyectan con `Select`) | `EnvaseRepository.GetAllAsync`, `EnvaseKardexRepository.GetAllMovimientosKardexAsync` y `GetByClienteAsync` | Paginar con `Pagina<T>` y `ReglasPaginacion` |
| `catch` propio para los choques de versión y de índices únicos, en vez de `Guardado` | `ArticuloRepository`, `ClienteRepository`, `EnvaseRepository` y `AutorizadoCuentaCorrienteRepository` | Pasarlos a `Guardado` |
| Errores definidos y sin uso | `Errors.Clientes.NoCreado` y `NoActualizado`, `Errors.Generales.NoEncontrado` | No usarlos en código nuevo: hay errores más precisos |
| Errores `NotFound` de listas, definidos y sin uso (se conservan para uso futuro) | `Errors.Envases.EnvasesNoEncontrados`, `TiposMovimientoNoEncontrados`, `MovimientosClienteNoEncontrados` | No los uses para responder 404 a una búsqueda vacía: eso es lista vacía. Solo si una regla exige que haya resultados |
| Entidades Biz mutables (`set` + `= null!`) | `Biz*/Entities` | Al escribir su lógica, pasar a `required`/`init` |

**Regla de convivencia**: no copies ninguno de estos patrones en código nuevo. Si tocás un archivo de la lista, migralo hacia la regla correspondiente.

### A futuro — decidido, todavía sin hacer

- **MFA para administradores, antes de producción** (decisión del usuario 2026-12-08). Hoy un administrador entra solo
  con usuario y clave: quien se la robe crea usuarios, da permisos y resetea claves. Plan: segundo factor TOTP (código
  de 6 dígitos de una app autenticadora) para quien tenga `USUARIOS_ADMINISTRAR`. Es una etapa propia: tablas nuevas (el
  secreto del usuario y sus códigos de recuperación, que aplica el usuario), un paso más en el login y la pantalla en la
  UI. No lo empieces sin que se pida.

### Propagar y acumular errores de `Result`

**Propagar un fallo** a un `Result` de otro tipo: `resultado.ToFailure<TOut>()` (`BizCore/Results/ResultPropagacionExtensions`).
Nunca escribas `Result<A>.Failure([.. otro.Errors])` a mano. Ojo: sobre un `Result` exitoso lanza `ArgumentException`,
así que llamalo solo en la rama de fallo. Ver `AddClienteUseCase` y `UpdateClienteUseCase`.

**`Notificacion` (notification pattern)** — `BizCore/Results/Notificacion`. En un caso de uso, las validaciones
**independientes** (reglas de dominio, duplicados, referencias inexistentes) se acumulan con `notificacion.Agregar(...)`
y se devuelven todas juntas con `notificacion.ToFailure<T>()`. Las **escrituras** cortan en el primer error.
Ojo: `ToActionResult` toma el status HTTP del **primer** error acumulado.
