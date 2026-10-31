# AGENTS.md — MIGASOFT

Monorepo con dos soluciones .NET 10 independientes: `MIGASOFT_API/` (ASP.NET Core Web API) y
`MIGASOFT_UI/` (cliente WPF). El dominio, los nombres de clases y los mensajes al usuario van **en español**.

## 0. El versionado es del humano — no lo toques nunca

**NUNCA** ejecutes `git add`, `git commit`, `git commit --amend`, `git rebase`, `git merge`, `git push`,
`git tag`, ni abras pull requests. Lo maneja **siempre** el humano, sin excepción y sin que haga falta que te lo pida.

Dejá los cambios en el *working tree* y reportá qué tocaste. Él decide qué entra.
Git de **solo lectura** sí está permitido para entender el estado: `git status`, `git diff`, `git log`.

## 1. Reglas inquebrantables

- **Nunca cruces la dirección de dependencias:** `Business` no conoce EF Core, `DataClass` ni `System.Windows`.
- **La API no tiene autenticación ni autorización.** No asumas usuario logueado: el usuario de auditoría está
  hardcodeado en `1`. No inventes un login ni agregues `[Authorize]` por iniciativa propia.
- **Nunca agregues `Version=` a un `<PackageReference>`.** Hay Administración Central de Paquetes: la versión
  vive en `Directory.Packages.props`. No actualices versiones por iniciativa propia.
- **Nunca metas secretos ni valores atados a una máquina al repo:** connection strings, rutas absolutas,
  tokens, `bin/`, `obj/`.
- **No inventes tests ni comandos de test.** No existe proyecto de tests en el repo.
- **No refactorices en grande si no se te pidió.**
- Si una regla no se puede cumplir por una limitación real del código, **decilo explícitamente**.
  Nunca simules que la cumpliste.

## 2. Invariantes del dominio de envases — no las rompas

- `Impacto` del tipo de movimiento: `'S'` suma stock y baja la deuda del cliente; `'R'` resta stock y sube la deuda.
- No se permite stock negativo ni que el cliente quede con envases a favor.
- `Cantidad > 0`, validado en FluentValidation y en un `CHECK` de SQL.
- `IdCliente == 0` o `null` significa ajuste: no toca el saldo del cliente.

Si tocás una regla de negocio, tiene que existir un test que falle sin tu cambio. Si no hay proyecto de tests, crearlo es parte del trabajo.

## 3. Comandos

```powershell
dotnet build MIGASOFT_API/Source/MIGASOFT_API/MIGASOFT_API.slnx
dotnet run   --project MIGASOFT_API/Source/ApiWeb/ApiWeb/ApiWeb.csproj

dotnet build MIGASOFT_UI/Source/MIGASOFT/MIGASOFT.slnx
dotnet run   --project MIGASOFT_UI/Source/MIGASOFT/MIGASOFT.App/MIGASOFT.App/MIGASOFT.App.csproj
```

- SDK .NET 10 (verificado con 10.0.402), sin `global.json`.
- La salida de compilación va a `<área>/bin` vía `root.marker`: no la muevas ni la versiones.
- Swagger solo en Development: `https://localhost:7137/swagger`.

## 4. Arquitectura — brújula, no mapa

Vas a leer el código igual; esto es solo para saber dónde va cada cosa.

**API** — puertos y adaptadores (nomenclatura Biz/DC):

```
ApiWeb (composition root)  →  Business (Biz*)  ←  DataClass (DC*)  →  DCShared (EF Core)
```

- `Business`: entidades, `UseCases`, `QueryResults` y **puertos (interfaces)**. No conoce EF Core ni `DataClass`.
- `DataClass`: implementa los puertos — `Repository`, `Presenter`, `Mapper`, `DTO`.
- `DCShared`: `AppDbContext` y las clases `*Model` de persistencia.
- **Escritura**: `Controller` → valida → caso de uso o `IRepository<T>` → `Repository`.
- **Lectura con transformación**: `Repository` → `QueryResult` → `UseCase` → `Presenter` → `DTO` → `ApiResponse<T>`.

**UI**: `MIGASOFT.App` (composition root, `App.OnStartup` registra todo) → `Presentation/*` (`UserControl` `frm*`)
→ `Services/*` (HttpClient `"Api"`) → `DTOs/*`. **No hay MVVM todavía**: es un objetivo, no el estado actual.

## 5. Convenciones

- **Respuesta**: toda acción devuelve `ApiResponse<T>` — `Ok(new ApiResponse<T> { IsSuccess = true, Message = "...", Data = x })`.
- **Controladores**: `[Route("MIGASOFT/[controller]")]` + `[ApiController]`, cada acción con `Name = "..."` (la UI arma sus rutas relativas a `MIGASOFT/`).
- **Errores**: lanzá excepciones de dominio y dejá que el middleware las traduzca — `NotFoundException` 404, `ValidationException` 400, `BusinessException` 422, `ArgumentNullException` 400, cualquier otra 500.
- **Validación**: FluentValidation (`AbstractValidator<T>`) en `ApiWeb/Validators/<Área>/`, registrada **a mano** en `Program.cs`.
- **Persistencia**: proyección con `Select` directo a la entidad de negocio. `NotFoundException` solo cuando una búsqueda **por id** no devuelve nada. Los nombres de tabla se remapean a singular en `AppDbContext.OnModelCreating` con `ToTable(...)`.
- **Escrituras multi-tabla**: transacción explícita con `RollbackAsync` en el `catch` y caché por clave. Ver `EnvaseKardexRepository.RegistrarMovimientoAsync`.
- **Registro de servicios**: siempre en `Program.cs` (API) o `App.OnStartup` (UI). **No hay escaneo automático de ensamblados.**
- **Dónde vive la lógica**: en el dominio o en el `UseCase`. Un `Repository` traduce entre persistencia y dominio — **no decide reglas**.
- **Casos de uso**: toda operación con lógica es un caso de uso resuelto por DI. Nunca `new` dentro de un controlador.
- **Sin abstracciones duplicadas**: antes de crear una interfaz o servicio, verificá si ya existe uno equivalente.

## 6. Estándar obligatorio para código nuevo

El repo **todavía no cumple** varias de estas. Aplicalas igual en lo nuevo: **nunca copies lo viejo.**

**Código limpio** — nombres con el sufijo `Async` (`GetAllAsync`, no `GetAllASync`); sin código muerto, comentado ni stubs; sin valores mágicos: el usuario de auditoría, los estados, los impactos y los límites salen de constantes o configuración con nombre, no de literales como el `1` hardcodeado.

**Prácticas .NET modernas que hoy no existen en el repo**
- **`CancellationToken`** de punta a punta: toda acción de controlador y todo método async que toca I/O lo recibe y lo propaga hasta EF Core.
- **`record`** para contratos inmutables: DTOs, `QueryResult` y payloads. No clases con setters.
- **Nullability real**: `Nullable` está activo. Toda propiedad no nullable se declara `required` o se inicializa. **No dejes warnings CS8618 nuevos.**
- **`IOptions<T>`** para configuración tipada, en vez de `Configuration["clave"]` disperso.
- **`ILogger<T>`** con logging estructurado (parámetros, no concatenación) en casos de uso y adaptadores que deciden.
- **`TimeProvider`** inyectado para el tiempo. No llames `DateTime.Now` ni `DateTime.UtcNow` en la lógica. **Un solo origen de tiempo, en UTC.**
- Sin estado compartido mutable en servicios singleton.

**Rendimiento**
- Ninguna consulta trae una tabla completa: `Take`/paginación, `AsNoTracking()` en lo de solo lectura, `Select` antes de materializar y nada de consultar dentro de un `foreach`.
- Async de punta a punta, sin `.Result` ni `.Wait()`.

Lo que el repo **ya hace bien** y hay que conservar: el kardex escribe en una sola transacción con un único
`SaveChangesAsync` y caché por clave, y las llamadas WPF usan `await` con botón deshabilitado y `try/finally`.

## 7. Antes de dar algo por terminado

1. Compilá la solución que tocaste y confirmá **0 errores**.
2. **No agregues warnings nuevos.** Si tocaste un archivo, dejalo con menos de los que tenía.
3. Si cambiaste una regla de negocio, tiene que haber un test que falle sin tu cambio.
4. Si tocaste un contrato (DTO de API o UI), verificá **los dos lados**: renombrar un campo rompe la UI en silencio porque el JSON se deserializa sin validación.
5. Si cambiaste el esquema, actualizá el script SQL **y** el `*Model` **y** `AppDbContext`.

## 8. Recetas

**Agregar un endpoint**, en este orden:
`Entidad` (`Biz<Área>/Entities`) → `puerto` (`Biz<Área>/Interfaces`) → `Repository` (`DC<Área>/Repository`)
→ `UseCase` con la lógica (`Biz<Área>/UseCases`) → `QueryResult` + `Presenter` + `DTO` si la lectura necesita
otra forma → `Validator` (`ApiWeb/Validators/<Área>`) → acción devolviendo `ApiResponse<T>` con `CancellationToken`
→ **registrar todo en `Program.cs`**.

**Cambiar el esquema de la base** — no hay migraciones EF, hay que hacer las tres cosas juntas:
script en `MIGASOFT_API/DataBase/Tablas/*.sql` **+** clase `*Model` en `DCShared/Models/` **+** `AppDbContext`
(`DbSet` y `ToTable`); ajustá también los `Select` que la usan.

## 9. Trampas y deuda

### Trampas — cosas que no se ven en el código

- Hay rutas **excluidas de compilación** donde poner archivos no hace nada, en silencio: `ApiWeb/Validators/Clientes/**`, `BizClientes/Interfaces/**`, `BizClientes/UseCases/**`.
- `DCGenerics/Repository/GenericRepository.cs` lanza `NotImplementedException` y no está registrado: no lo uses.
- `DCEnvases/Mappers/EnvaseMapper.cs` es un stub vacío y no está registrado.
- `ApiWeb/appsettings.json` tiene un connection string atado a una máquina (`Server=FACUU\FACU`) y está versionado. Movelo a `appsettings.Development.json` o a user-secrets.
- Warnings preexistentes que **no** tenés que "arreglar" de paso: NU1903/NU1902 (`System.Security.Cryptography.Pkcs` 9.0.4 trae vulnerabilidades transitivas) y NU1507 (doble origen de paquetes).
- La UI apunta a `https://localhost:7137/MIGASOFT/`: si la API no está levantada, falla en runtime, no al compilar.

### Deuda — NO imites estos patrones

| Deuda | Dónde | Al tocar ese código |
|---|---|---|
| Las reglas de negocio viven en el `Repository` y el `UseCase` es un pass-through | `EnvaseKardexRepository.RegistrarMovimientoAsync`, `AddMovimientoEnvaseKardexUseCase` | Toda regla nueva va al `UseCase`, no al repositorio |
| `FechaMovimiento` se valida y después se descarta | `EnvaseKardexRepository.cs:143` | Respetar la fecha recibida o sacarla del contrato |
| `DateTime.Now` (local) mezclado con `DateTime.UtcNow` | API y UI | Unificar en UTC vía `TimeProvider` |
| El controlador hace `new` del caso de uso a mano | `EnvasesController` | Resolverlo por DI |
| La presentación depende de los DTO del adaptador | `ApiWeb` → `DCEnvases.DTO` | El DTO de salida pertenece al núcleo |
| Consultas sin tope y sin `AsNoTracking` | `GetAllEnvasesAsync`, `GetAllMovimientosKardexAsync` | Paginar y agregar `AsNoTracking` |
| Una búsqueda sin resultados devuelve 404 | `EnvaseRepository`, `ClienteRepository` | Lista vacía; 404 solo para un recurso por id |
| Abstracciones y servicios HTTP duplicados (`PutAsync` agrega el id en uno y en el otro no) | `IPresenter`/`IEnvasesPresenter`, `IGeneric*Repository`/`I*Repository`, `GenericService`/`EvasesGenericService` | Unificar en uno solo y borrar el resto |
| `FluentValidation.AspNetCore` declarado y sin uso | `ApiWeb.csproj` | Eliminar la referencia y su `PackageVersion` |
| La UI no tiene MVVM: todo en code-behind | `Presentation/*` | Al migrar una pantalla, separar ViewModel y bindings |
| `GenericRepository` con `NotImplementedException` y sin registrar | `DCGenerics` | Eliminarlo o implementarlo |
| Carpetas excluidas de compilación | `Validators/Clientes/**`, `BizClientes/**` | Eliminarlas o reincorporarlas |
| No hay proyecto de tests | todo el repo | Crear la solución de tests antes de tocar reglas de negocio |

**Regla de convivencia**: no copies ninguno de estos patrones en código nuevo. Si tocás un archivo de la lista, migralo hacia la regla correspondiente.
