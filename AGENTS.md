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
  exige estar autenticado y, salvo los catálogos de solo lectura, un permiso (ver "Seguridad" en §4). Se está
  construyendo por etapas: hasta que entre la autorización, los requests todavía traen `userId` (deuda en §9).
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
- **Pendiente para Facturación** (todavía no hay código que lo aplique): un comprobante a cuenta corriente solo se emite
  si su `ClienteId` es el titular de la cuenta o un autorizado **vigente y activo** de esa cuenta.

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
- SDK .NET 10 (verificado con 10.0.402). `global.json` **no** fija el SDK: solo activa Microsoft.Testing.Platform
  para `dotnet test` (xUnit v3 lo exige en .NET 10). No le agregues una sección `sdk`.
- La salida de compilación va a `bin/` en la raíz vía `root.marker`: no la muevas ni la versiones.
- Swagger solo en Development: `https://localhost:7137/swagger`.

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
| **Persistencia** | `DataClass/DCCore` | `Persistence/Generated` (`AppDbContext` + entidades scaffoldeadas) y `Transactions/UnitOfWork`. De `Business` solo referencia `BizCore` |
| **Presentación** | `ApiWeb` | `Controllers/<Área>`, `Contracts/<Área>` (requests y DTO de salida), `Presenters/<Área>`, `Validators/<Área>`, `Responses` (`ApiResponse<T>`, `ApiError`), `Extensions`, `Middleware`, `Time` |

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
| `BizCatalogos` | Catálogos transversales: Moneda, Sucursal, Provincia, Localidad |
| `BizClientes` | Ficha del cliente: Cliente, ClienteDireccion, ClienteContacto y sus tipos |
| `BizDocumentos` | La identidad y la numeración de todo documento: Documento (cabecera común), TipoComprobante, TipoComprobanteGrupo, SecuenciaObjeto, SecuenciaNumerica |
| `BizArticulos` | Articulo, ArticuloCodigo, ArticuloTipo, UnidadMedida, y el stock general: ArticuloStock, ArticuloKardex |
| `BizImpuestos` | AlicuotaIVA, CategoriaIVA |
| `BizListaPrecio` | ListaPrecio, ListaPrecioDetalle, ClienteListaPrecio |
| `BizEnvases` | Envase, EnvaseStock, EnvaseKardex, ClienteEnvaseSaldo |
| `BizFacturacion` | El comprobante de clientes y **cómo se cobra**: Comprobante, ComprobanteDetalle, ComprobanteCAE, ComprobanteMedioPago, TipoMedioPago, MarcaTarjeta, PlanFinanciacion, CondicionVenta |
| `BizCuentasCorrientes` | La deuda: ClienteCuentaCorriente, ClienteCuentaCorrienteAutorizado, ComprobanteVencimiento, Imputacion, TasaMora |
| `BizTesoreria` | El instrumento físico y su recorrido: Banco, Cheque, ChequeKardex, ChequeKardexTipoMov |
| `BizSeguridad` | Usuarios y accesos: Usuario, Grupo, UsuarioGrupo, Permiso, GrupoPermiso, UsuarioPermiso, Opcion, UsuarioSesion, UsuarioEventoSeguridad |

**Criterio de pertenencia:** una entidad va al módulo dueño de su ciclo de vida, no al de la tabla a la que apunta.
Prueba: un cheque existe aunque no haya comprobante (Tesorería); un `ComprobanteMedioPago` no existe sin
comprobante (Facturación).

**Dependencias entre módulos `Biz`:** están permitidas, pero **siempre en un solo sentido**: nunca un ciclo.
Hoy existe `BizClientes` → `BizCuentasCorrientes` (el alta de cliente crea su cuenta corriente). Por eso
`BizCuentasCorrientes` **nunca** referencia `BizClientes`: conoce al cliente solo por su `ClienteId`.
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
El bloqueo es de una sola fila: solo esperan dos emisiones de la misma serie, nunca dos sucursales. Si el número tomado
ya existe (contador desincronizado), devuelve `DOC_NUMERO_EN_USO` (409) y el que emite deshace todo: el número nunca se
saltea solo.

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

**Seguridad** (`BizSeguridad`, en construcción por etapas):
- **Usuario**: el `Id` 1 es `SISTEMA`, autor de las semillas de los scripts; nunca tiene clave ni inicia sesión.
  `NombreUsuario` es único entre todas las filas: el de un usuario dado de baja no se reutiliza. Un administrador puede
  renombrarlo (queda en la bitácora y el nombre viejo queda libre). De la clave solo se guarda el hash.
  `SecurityStamp` cambia con todo evento de seguridad (clave, baja, cierre de sesiones) e invalida los tokens ya emitidos.
- **Auditoría**: `CreateUserId`, `UpdatedUserId`, `DeletedUserId` y `AnuladoUserId` tienen FK a `Usuario` en todas las
  tablas. Una tabla nueva con columnas de auditoría lleva las mismas FK.
- **Permisos**: `Permiso` es lo que controla la API. Permiso efectivo = los de sus grupos activos + los que se le
  permiten a él − los que se le deniegan a él (el denegar individual gana). La única definición es
  `ReglasPermisos.EsEfectivo`: no la repitas en SQL. El grupo `ADMINISTRADORES` recibe todo permiso nuevo en la semilla
  de `GrupoPermiso`.
- **Último administrador** (`GuardiaAdministradores`): un cambio no puede dejar sin usuarios activos con
  `USUARIOS_ADMINISTRAR` a un sistema que tenía alguno. **Toda escritura de seguridad toma el bloqueo
  `IBloqueoSeguridad` (sp_getapplock) dentro de su transacción, antes de leer**, y la guardia mira antes y después de
  escribir. Sin el bloqueo, dos administradores que se desactivan a la vez dejan el sistema sin ninguno (lo prueba
  `ConcurrenciaSeguridadTests`).
- **ABM**: nadie se desactiva ni se da de baja a sí mismo (`SEG_AUTOBAJA`); `SISTEMA` no se modifica
  (`SEG_USUARIO_SISTEMA`); un grupo con usuarios no se da de baja (`SEG_GRUPO_CON_USUARIOS`); el código de
  grupo no cambia después del alta. Desactivar o dar de baja a un usuario regenera su `SecurityStamp` y revoca sus
  sesiones.
- **Menú**: `Opcion` es el árbol del menú. Ocultar una opción es UX, no seguridad: la opción pide un permiso para
  mostrarse y la API controla ese mismo permiso. `Codigo` es la clave que la UI traduce a una pantalla registrada en
  código: nunca un path de DLL ni un nombre de clase. `Permiso` y `Opcion` solo se cargan por script.
- **Sesiones**: el refresh token se guarda como hash SHA-256 (`UsuarioSesion`), rota en cada renovación, y si se reusa uno
  ya rotado se revoca toda su familia. Los eventos de seguridad van a `UsuarioEventoSeguridad` (insert-only); un login
  fallido con un nombre inexistente no guarda el nombre tipeado (suele ser una clave escrita en el campo equivocado).

## 5. Convenciones

- **Errores con `Result`, no con excepciones.** Casos de uso y repositorios devuelven `Result` / `Result<T>` con
  un `AppError` del catálogo (ver §5.1). El controller hace `resultado.ToActionResult("mensaje")`.
- **Excepciones**: solo para lo inesperado. `ExceptionHandlingMiddleware` las loguea y responde 500 con `ApiResponse`.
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
  | Baja | `DELETE MIGASOFT/envases/{id:int}?userId=&rowVersion=` | `DeleteEnvase` | 200 |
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
  pantalla (`Cliente`, `Envase`, `Articulo`, `ListaPrecio`) y en hijos que se editan de a uno (`ListaPrecioDetalle`,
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

**Prefijos por área**: `GEN_` (generales), `CLI_` (Clientes), `CCT_` (Cuentas corrientes), `ENV_` (Envases), `ART_` (Artículos), `DOC_` (Documentos y numeración), `SEG_` (Seguridad). Un área nueva agrega su clase anidada en
`Errors` con su prefijo (p. ej. `Errors.Facturacion` → `FAC_`).

**`ErrorType` → HTTP** (lo traduce `ApiWeb/Extensions/ResultExtensions.ToActionResult`):

| `ErrorType` | HTTP | Cuándo |
|---|---|---|
| `Validation` | 400 | La entrada está mal formada o incompleta |
| `NotFound` | 404 | Un recurso pedido **por id** no existe (una búsqueda sin resultados es lista vacía, no 404) |
| `Conflict` | 409 | Choca con el estado actual (p. ej. un código duplicado) |
| `Business` | 422 | La entrada es válida pero viola una regla de negocio (p. ej. stock negativo) |
| `Unexpected` | 500 | Lo usa el middleware para excepciones no manejadas |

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

## 8. Recetas

**Agregar un endpoint**, en este orden:
`Entidad` (`Biz<Área>/Entities`) → `puerto` (`Biz<Área>/Interfaces`) → `Repository` (`DC<Área>/Repository`)
→ error en `Errors.<Área>` si hace falta → `UseCase` con la lógica (`Biz<Área>/UseCases`)
→ `QueryResult` + `Presenter` (`ApiWeb/Presenters/<Área>`) + `DTO` (`ApiWeb/Contracts/<Área>`) si la lectura necesita otra forma
→ request en `ApiWeb/Contracts/<Área>`
→ `Validator` (`ApiWeb/Validators/<Área>`) → acción con `CancellationToken` que devuelve `ToActionResult(...)`
→ **registrar todo en `Program.cs`**
→ **tests**: unidad de las ramas del caso de uso + integración del endpoint + aprobar la foto del contrato.

**Cambiar el esquema de la base** — DB-first, no hay migraciones EF:
1. Script en `DataBase/Tablas/<Tabla>.sql` y aplicarlo a la base.
2. Regenerar con el comando de `Documentacion/DbFirst_Scaffold.txt`.
3. Actualizar la entidad Biz espejo (§5) y los `Select` que la usan.
4. Correr los tests: la base `MIGASOFT_Tests` se recrea sola con el script nuevo. Si una tabla nueva referencia a otra
   con `FOREIGN KEY`, el orden de creación sale de esas referencias.

**Agregar un módulo `Biz<Área>`** (o `DC<Área>`): nombre en **plural** (`BizCuentasCorrientes`, no `BizCuentaCorriente`);
`Business/Biz<Área>/Biz<Área>/Biz<Área>.csproj` + `Business/Biz<Área>/Biz<Área>.slnx` + alta en
`Source/MIGASOFT_API/MIGASOFT_API.slnx` + `ProjectReference` en `Source/Tests/TestsArquitectura/TestsArquitectura.csproj`
(si no, las reglas de arquitectura no lo ven).

## 9. Trampas y deuda

### Trampas — cosas que no se ven en el código

- El connection string **no está en `appsettings.json`**: en desarrollo sale de user-secrets y en los servidores de la
  variable de entorno `ConnectionStrings__DefaultConnection`. Si falta, la API no arranca (chequeo en `Program.cs`).
  El scaffold también lo lee de user-secrets. Nunca lo vuelvas a poner en un archivo versionado.
- `FluentValidation.AspNetCore` **sí se usa** (`AddFluentValidationAutoValidation()` en `Program.cs`): no lo saques.
- `Serilog.Sinks.File` no aparece en ningún `.cs`, pero lo usa `appsettings.json`: no lo saques.
- Warnings preexistentes que **no** tenés que "arreglar" de paso: NU1903/NU1902 (`System.Security.Cryptography.Pkcs` 9.0.4
  trae vulnerabilidades transitivas) y NU1507 (doble origen de paquetes).
- Cuando dos pedidos crean a la vez la misma serie de numeración (o la misma fila de stock), el repositorio atrapa el
  choque del índice único y reintenta bien, pero EF igual deja el error en el log. Ese error no es una falla.
- Las columnas de auditoría tienen FK a `Usuario`: un `userId` que no existe hoy termina en 500 (`DbUpdateException`),
  hasta que el usuario salga del token. Los tests de integración usan los usuarios 1 (`SISTEMA`, de la semilla), 2 y 3
  (los crea `ApiFixture`). `Usuario`, `Grupo`, `Permiso`, `GrupoPermiso` y `Opcion` tienen semilla: Respawn no los vacía,
  así que los tests de `Seguridad` heredan de `PruebaSeguridad`, que borra los usuarios después del 3 y los grupos que
  no son `ADMINISTRADORES`. Ningún test modifica `ADMINISTRADORES` ni los usuarios 1 a 3.

### Deuda — NO imites estos patrones

| Deuda | Dónde | Al tocar ese código |
|---|---|---|
| Consultas sin tope (el tracking ya está resuelto: proyectan con `Select`) | `EnvaseRepository.GetAllAsync`, `EnvaseKardexRepository.GetAllMovimientosKardexAsync` | Paginar. Los `Include` de `GetAllMovimientosKardexAsync` sobran: con `Select` EF los ignora |
| Errores `NotFound` de listas, definidos y sin uso (se conservan para uso futuro) | `Errors.Envases.EnvasesNoEncontrados`, `TiposMovimientoNoEncontrados`, `MovimientosClienteNoEncontrados` | No los uses para responder 404 a una búsqueda vacía: eso es lista vacía. Solo si una regla exige que haya resultados |
| Entidades Biz mutables (`set` + `= null!`) | `Biz*/Entities` | Al escribir su lógica, pasar a `required`/`init` |
| `userId` en requests y en query (`?userId=`): el cliente dice quién es | Requests de `ApiWeb/Contracts` y acciones DELETE (también los de `Seguridad`) | Se elimina de todos los contratos juntos cuando entre la autorización |

**Regla de convivencia**: no copies ninguno de estos patrones en código nuevo. Si tocás un archivo de la lista, migralo hacia la regla correspondiente.

### Propagar y acumular errores de `Result`

**Propagar un fallo** a un `Result` de otro tipo: `resultado.ToFailure<TOut>()` (`BizCore/Results/ResultPropagacionExtensions`).
Nunca escribas `Result<A>.Failure([.. otro.Errors])` a mano. Ojo: sobre un `Result` exitoso lanza `ArgumentException`,
así que llamalo solo en la rama de fallo. Ver `AddClienteUseCase` y `UpdateClienteUseCase`.

**`Notificacion` (notification pattern)** — `BizCore/Results/Notificacion`. En un caso de uso, las validaciones
**independientes** (reglas de dominio, duplicados, referencias inexistentes) se acumulan con `notificacion.Agregar(...)`
y se devuelven todas juntas con `notificacion.ToFailure<T>()`. Las **escrituras** cortan en el primer error.
Ojo: `ToActionResult` toma el status HTTP del **primer** error acumulado.
