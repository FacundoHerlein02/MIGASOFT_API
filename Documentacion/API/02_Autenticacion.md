# 2. Autenticación

Todo endpoint exige un token, salvo el login, la renovación y `GET /health`. El token se consigue con usuario y clave
y se manda en cada request en el header `Authorization`.

## Camino rápido

1. `POST MIGASOFT/sesiones` con usuario y clave → devuelve `accessToken` y `refreshToken`.
2. Cada request lleva `Authorization: Bearer <accessToken>`.
3. Cuando el `accessToken` vence (15 minutos), `POST MIGASOFT/sesiones/renovaciones` con el `refreshToken` → par nuevo.
4. Al salir, `DELETE MIGASOFT/sesiones/actual`.

```http
POST /MIGASOFT/sesiones
Content-Type: application/json

{ "nombreUsuario": "jperez", "clave": "una clave larga", "cliente": "MIGASOFT.App 1.4.0" }
```

Responde **201**:

```json
{
  "isSuccess": true,
  "message": "Sesión iniciada.",
  "data": {
    "accessToken": "eyJhbGciOi...",
    "accessTokenExpiraUtc": "2026-12-08T13:15:00",
    "refreshToken": "q2V...",
    "sesionExpiraUtc": "2026-12-09T01:00:00",
    "usuario": {
      "id": 4,
      "nombreUsuario": "jperez",
      "nombre": "Juan",
      "apellido": "Pérez",
      "debeCambiarClave": false,
      "permisos": [ "CLIENTES_VER", "CLIENTES_ALTA" ]
    }
  }
}
```

Los `permisos` de la respuesta son los efectivos del usuario: la UI los usa para habilitar botones. Las fechas `*Utc`
están en UTC aunque vengan sin la `Z` (ver [Convenciones](03_Convenciones.md#fechas)).

> El `refreshToken` sale **una sola vez**: la API guarda solo su hash y no lo puede volver a dar. Guardalo en el cliente.

En Swagger: hacé el login, copiá el `accessToken`, botón **Authorize** y pegalo **sin** la palabra `Bearer`.

## Los dos tokens

| Token | Dura | Para qué |
|---|---|---|
| `accessToken` (JWT) | `MinutosToken` (15) | Va en cada request. Lleva solo usuario, sesión y `SecurityStamp`: **no lleva permisos** |
| `refreshToken` | Hasta `sesionExpiraUtc` (`HorasSesion`: 12 desde el login) | Pedir un `accessToken` nuevo sin volver a pedir la clave |

Renovar **no** estira la sesión: a las 12 horas del login hay que volver a iniciar sesión.

### Rotación estricta del refresh token

Cada renovación devuelve un `refreshToken` nuevo y el anterior deja de valer. Si llega uno ya usado, aunque sea un
reintento legítimo o dos renovaciones simultáneas, la API **revoca toda la sesión** y hay que volver a entrar. Por eso
el cliente tiene que renovar **una sola vez a la vez** y guardar el token nuevo antes de usarlo.

## Qué se valida en cada request

Con cada token, la API consulta la base (`ValidarSesionUseCase`): sesión abierta y sin vencer, usuario activo y
`SecurityStamp` igual al del token. Ahí mismo trae los permisos. Consecuencia: **un cambio en la base corta o cambia el
acceso al instante**, sin esperar a que el token venza (baja de un usuario, cambio de clave, permiso quitado).

## Respuestas de seguridad

| Status | Código | Cuándo | Qué hace el cliente |
|---|---|---|---|
| 401 | `SEG_CREDENCIALES_INVALIDAS` | Usuario inexistente, clave incorrecta, sin clave o inactivo (no se distingue a propósito) | Mostrar el mensaje |
| 401 | `SEG_USUARIO_BLOQUEADO` | 5 intentos fallidos: bloqueado 15 minutos. El mensaje dice cuánto falta | Esperar |
| 401 | `SEG_SESION_INVALIDA` | Token vencido, sesión cerrada o revocada, stamp cambiado | Renovar; si falla, volver al login |
| 403 | `SEG_SIN_PERMISO` | El token vale pero falta el permiso de la acción | Ocultar o deshabilitar la acción |
| 403 | `SEG_DEBE_CAMBIAR_CLAVE` | El usuario tiene clave temporal | Llevarlo a cambiar la clave |
| 429 | `SEG_DEMASIADOS_INTENTOS` | Más de 10 ingresos por minuto desde la misma IP (login, renovación y cambio de clave comparten el límite) | Esperar un minuto |

Los valores (15, 12, 5, 10) viven en la sección `Autenticacion` del `appsettings.json` y pueden cambiar por entorno.

## Clave temporal

Un usuario nuevo nace **sin clave**: no puede entrar hasta que un administrador se la resetee
(`POST MIGASOFT/usuarios/{id}/reseteos-clave`), que devuelve una temporal **una sola vez**. Con clave temporal, todo
responde 403 `SEG_DEBE_CAMBIAR_CLAVE` menos:

- `GET MIGASOFT/sesiones/actual` y `DELETE MIGASOFT/sesiones/actual`
- `PUT MIGASOFT/usuarios/actual/clave`

El cambio de clave pide la actual (o la temporal) y la nueva. Devuelve un **`accessToken` nuevo**: el anterior ya no
vale porque cambió el stamp. El `refreshToken` sigue siendo el mismo. Cierra las otras sesiones del usuario.

Qué clave se acepta: de 10 a 128 caracteres, sin contener el nombre de usuario y distinta de la actual. Sin reglas de
combinación ni vencimiento.

## Permisos

Cada acción declara qué exige:

- **Solo token** (`[Authorize]`): lo propio del usuario y los catálogos de solo lectura.
- **Token y permiso** (`[RequierePermiso]`): el resto. Los permisos van por módulo: `VER`, `ALTA`, `MODIFICAR`, `BAJA`,
  y algunos propios (`STOCK_AJUSTAR`, `ENVASES_MOVIMIENTOS`). Todo Seguridad pide `USUARIOS_ADMINISTRAR`.

El permiso efectivo de un usuario = los de sus grupos activos + los que se le permiten a él − los que se le deniegan a
él (denegar gana). La tabla completa está en [Seguridad](Modulos/Seguridad.md#permisos).

El menú que ve el usuario sale de `GET MIGASOFT/usuarios/actual/menu`. Ocultar una opción es UX, no seguridad: la API
controla el mismo permiso en el endpoint.

## Si nadie puede entrar

Desde el servidor, con el mismo ejecutable (no levanta el web server):

| Comando | Para qué | Cuándo funciona |
|---|---|---|
| `ApiWeb crear-admin <usuario> <nombre> <apellido>` | Crea el primer administrador, en el grupo `ADMINISTRADORES` | Solo si no hay ningún administrador activo |
| `ApiWeb resetear-clave <usuario>` | Le da una clave temporal, lo desbloquea y le cierra todas las sesiones | Siempre |

Los comandos usan la misma configuración que la API: si falta la connection string o la clave de firma, no corren.

### En desarrollo

Desde `MIGASOFT_API/`. Con `dotnet run`, los argumentos del comando van después de `--`:

```powershell
# Primer administrador (un nombre o apellido con espacios va entre comillas)
dotnet run --project Source/ApiWeb/ApiWeb/ApiWeb.csproj -- crear-admin admin "María José" Pérez

# Recuperar el acceso de un usuario
dotnet run --project Source/ApiWeb/ApiWeb/ApiWeb.csproj -- resetear-clave admin
```

### En el servidor

Desde la carpeta donde está publicada la API, con las variables de entorno `ConnectionStrings__DefaultConnection` y
`Autenticacion__ClaveFirma` cargadas (las mismas que usa el servicio):

```powershell
.\ApiWeb.exe crear-admin admin "María José" Pérez
.\ApiWeb.exe resetear-clave jgomez
```

### Qué imprime

```text
> .\ApiWeb.exe crear-admin admin "María José" Pérez
Administrador admin creado.
Clave temporal: <clave generada>
Se muestra una sola vez: pasásela al usuario. La tiene que cambiar al ingresar.

> .\ApiWeb.exe resetear-clave jgomez
Clave de jgomez reseteada: quedó desbloqueado y se le cerraron todas las sesiones.
Clave temporal: <clave generada>
Se muestra una sola vez: pasásela al usuario. La tiene que cambiar al ingresar.

> .\ApiWeb.exe crear-admin otro Juan Pérez
Error SEG_ADMINISTRADOR_EXISTENTE: <mensaje>
```

Con la clave temporal, el usuario inicia sesión y lo primero que hace es cambiarla
(`PUT MIGASOFT/usuarios/actual/clave`, ver el paso 2 del [Quickstart](04_Quickstart.md)): hasta entonces, todo lo demás
responde 403 `SEG_DEBE_CAMBIAR_CLAVE`.

### Detalles

- Corren el comando, imprimen el resultado y salen. Salida: `0` bien, `1` error de negocio, `2` argumentos mal (muestra
  la ayuda).
- La clave temporal se imprime **una sola vez** en la consola y nunca va al log. El usuario la cambia en su primer
  ingreso.
- En la bitácora el autor queda como `SISTEMA`, y el detalle dice qué usuario de Windows corrió el comando y en qué
  máquina. La frontera de confianza es el acceso al servidor.

Siguiente: [Convenciones](03_Convenciones.md).
