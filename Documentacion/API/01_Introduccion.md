# 1. Introducción

La API de MIGASOFT es el backend del sistema de gestión comercial: clientes, cuentas corrientes, artículos y stock,
envases retornables y la seguridad de quienes lo usan. Hoy su único consumidor es el cliente de escritorio WPF
(`MIGASOFT_UI`), que deserializa el JSON de la API **sin validación**: por eso el contrato se cuida tanto (ver
[Convenciones](03_Convenciones.md#el-contrato-es-sagrado)).

## URL base

Todas las rutas de negocio cuelgan de `/MIGASOFT/`.

| Entorno | URL base | Swagger |
|---|---|---|
| Desarrollo (perfil `https`) | `https://localhost:7137/MIGASOFT/` | `https://localhost:7137/swagger` |
| Desarrollo (perfil `http`) | `http://localhost:5126/MIGASOFT/` | `http://localhost:5126/swagger` |
| Servidores | La que defina el despliegue: el repo no fija ninguna | No se publica (solo en Development) |

Fuera de las rutas de negocio hay una sola: `GET /health`, anónima, para el monitoreo. Responde `200 Healthy` si llega a
la base y `503 Unhealthy` si no, sin detalle (el detalle queda en el log).

## Cómo está armada

Clean Architecture: las dependencias apuntan hacia adentro.

```
ApiWeb (controllers, validación, presenters)  →  Business (dominio y casos de uso)  ←  DataClass (EF Core, SQL Server)
```

- Un request entra por un **controller**, que solo orquesta.
- **FluentValidation** rechaza la entrada mal formada antes de llegar al dominio (400).
- El **caso de uso** aplica las reglas y devuelve un `Result`: nunca lanza excepciones para errores esperados.
- El **repositorio** traduce entre la base y el dominio.

El detalle de capas, módulos y convenciones de código está en `AGENTS.md` (§4 y §5).

## Requisitos para levantarla en desarrollo

| Qué | Dónde |
|---|---|
| SDK .NET 10 | Instalado en la máquina |
| SQL Server con la base `MIGASOFT` | Scripts en `DataBase/` |
| `ConnectionStrings:DefaultConnection` | user-secrets de `ApiWeb` (nunca en un archivo versionado) |
| `Autenticacion:ClaveFirma` (32 bytes o más, al azar) | user-secrets de `ApiWeb` |
| Primer administrador | `dotnet run --project Source/ApiWeb/ApiWeb/ApiWeb.csproj -- crear-admin <usuario> <nombre> <apellido>` |

Sin la connection string o sin la clave de firma, la API no arranca. En los servidores, las dos van por variable de
entorno: `ConnectionStrings__DefaultConnection` y `Autenticacion__ClaveFirma`.

### Generar la clave de firma

En PowerShell, desde `MIGASOFT_API/`:

```powershell
$bytes = New-Object byte[] 48
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
dotnet user-secrets set "Autenticacion:ClaveFirma" ([Convert]::ToBase64String($bytes)) --project Source/ApiWeb/ApiWeb
```

Cada entorno tiene su propia clave. Si la cambiás, se invalidan todos los tokens emitidos y todos tienen que volver a
iniciar sesión.

Siguiente: [Autenticación](02_Autenticacion.md).
