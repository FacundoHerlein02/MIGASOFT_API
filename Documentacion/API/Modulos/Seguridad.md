# Seguridad

Quién entra al sistema y qué puede hacer: usuarios, grupos, permisos, sesiones y el menú. Cómo se consume desde un
cliente (login, tokens, clave temporal) está en [Autenticación](../02_Autenticacion.md); acá está cómo funciona por
dentro.

## Conceptos

| Concepto | Qué es |
|---|---|
| Usuario | Quien opera. `NombreUsuario` único para siempre: el de un usuario dado de baja no se reutiliza |
| `SISTEMA` | Usuario `Id` 1. Autor de las semillas y de los comandos de consola. Nunca tiene clave ni inicia sesión |
| Grupo | Conjunto de permisos. Un usuario puede estar en varios |
| Permiso | Lo que controla la API (`CLIENTES_ALTA`, `STOCK_VER`…). Se carga **solo por script** |
| Excepción | Un permiso que se le permite o deniega a un usuario puntual, por encima de sus grupos |
| Opción | Un nodo del menú. Pide un permiso para mostrarse. Se carga solo por script |
| Sesión | Un login: dura 12 horas y se renueva con el refresh token |
| `SecurityStamp` | Sello del usuario. Cambia con todo evento de seguridad e invalida los tokens ya emitidos |
| Bitácora | `UsuarioEventoSeguridad`: logins, fallos, bloqueos, resets, cambios de acceso. Solo inserción |

## Permisos

**Permiso efectivo** = los de sus grupos activos + los que se le permiten a él − los que se le deniegan a él.
**Denegar gana.** La única definición está en `ReglasPermisos.EsEfectivo`.

| Módulo | Permisos |
|---|---|
| Clientes | `CLIENTES_VER`, `CLIENTES_ALTA`, `CLIENTES_MODIFICAR`, `CLIENTES_BAJA` |
| Cuentas corrientes | `CUENTAS_CORRIENTES_VER`, `_ALTA`, `_MODIFICAR`, `_BAJA` |
| Artículos | `ARTICULOS_VER`, `ARTICULOS_ALTA`, `ARTICULOS_MODIFICAR`, `ARTICULOS_BAJA` |
| Stock | `STOCK_VER`, `STOCK_AJUSTAR`, `STOCK_TRANSFERIR` |
| Envases | `ENVASES_VER`, `ENVASES_ALTA`, `ENVASES_MODIFICAR`, `ENVASES_BAJA`, `ENVASES_MOVIMIENTOS` |
| Seguridad | `USUARIOS_ADMINISTRAR` (todo el módulo) |
| Listas de precio | `LISTAS_PRECIO_VER`, `LISTAS_PRECIO_ALTA`, `LISTAS_PRECIO_MODIFICAR` (incluye los precios y las listas de cada cliente), `LISTAS_PRECIO_BAJA` |
| Sucursales | `SUCURSALES_ALTA`, `SUCURSALES_MODIFICAR`, `SUCURSALES_BAJA` (consultarlas pide solo el token) |
| Comprobantes | `COMPROBANTES_VER`, `COMPROBANTES_EMITIR`, `COMPROBANTES_CAMBIAR_PRECIO` (cambiar el precio o dar un descuento al emitir) |
| Financiación | `FINANCIACION_ALTA`, `FINANCIACION_MODIFICAR` (incluye el descuento de las condiciones de venta), `FINANCIACION_BAJA` (consultar pide solo el token) |
| Catálogos de negocio | `CATALOGOS_ALTA`, `CATALOGOS_MODIFICAR`, `CATALOGOS_BAJA` (hoy, localidades) |

El grupo `ADMINISTRADORES` recibe todo permiso nuevo en la semilla. Los permisos **no viajan en el token**: se leen de
la base en cada request, así que quitar uno corta el acceso al instante.

## Reglas

| Regla | Error |
|---|---|
| Nadie se desactiva ni se da de baja a sí mismo | `SEG_AUTOBAJA` |
| `SISTEMA` no se modifica ni se da de baja | `SEG_USUARIO_SISTEMA` |
| Ningún cambio deja al sistema sin usuarios activos con `USUARIOS_ADMINISTRAR` | `SEG_ULTIMO_ADMINISTRADOR` |
| Un grupo con usuarios no se da de baja | `SEG_GRUPO_CON_USUARIOS` |
| El código de un grupo no cambia después del alta | — |
| Desactivar o dar de baja a un usuario regenera su stamp y le cierra las sesiones | — |
| Un usuario nuevo nace sin clave: entra recién con una temporal de un reseteo | — |
| De la clave se guarda solo el hash (PBKDF2). Nunca se loguea, ni la temporal | — |

### Login

- Usuario inexistente, clave incorrecta, sin clave e inactivo responden **lo mismo** (`SEG_CREDENCIALES_INVALIDAS`).
  Con un nombre inexistente igual se calcula un hash, para que tarde lo mismo y no revele qué usuarios existen.
- Tras 5 fallos, 15 minutos bloqueado (`SEG_USUARIO_BLOQUEADO`). Bloqueado, la clave ni se verifica.
- Un login fallido con un nombre inexistente no guarda el nombre tipeado en la bitácora (suele ser una clave escrita
  en el campo equivocado).
- Límite de 10 ingresos por minuto por IP, compartido con la renovación y el cambio de clave. Una IPv6 cuenta por su
  bloque /64. Detrás de un proxy, la IP sale de `X-Forwarded-For` solo si el proxy está en `Proxies:Confiables`.

### Sesiones

- El refresh token se guarda como hash SHA-256 y **rota** en cada renovación. Si llega uno ya rotado, se revoca toda la
  familia de la sesión (evento `REUSO_TOKEN`). Decisión de diseño: rotación estricta, sin ventana de gracia.
- Renovar no estira el tope de 12 horas desde el login.
- El logout revoca solo la sesión del token; las otras del usuario siguen abiertas.

### Concurrencia

Toda escritura que cambia accesos, estado o sesiones de un usuario toma un **bloqueo de aplicación**
(`IBloqueoSeguridad`, `sp_getapplock`) dentro de su transacción, antes de leer. Sin eso, dos administradores que se
desactivan a la vez dejarían el sistema sin ninguno. El login, la renovación y el logout no lo toman: usan `UPDATE`
atómicos. Lo que verifica una clave (login, cambio de clave) escribe **condicionado al stamp leído**: si otra operación
lo cambió mientras se verificaba la clave, la escritura no se aplica.

### Menú

`GET MIGASOFT/usuarios/actual/menu` devuelve el árbol que ve el usuario (`ReglasMenu.Visibles`):

- Una opción con permiso se ve si el permiso está entre los efectivos de la sesión.
- Una carpeta (sin permiso) se ve si le queda alguna hija visible.
- Lo que cuelga de una opción que no se ve tampoco se ve.
- Cada nivel se ordena por `Orden` y `Codigo`. `Codigo` es la clave que la UI traduce a una pantalla registrada.

## Endpoints

| Método y ruta | Permiso | Qué hace |
|---|---|---|
| `POST MIGASOFT/sesiones` | Anónimo | Login |
| `POST MIGASOFT/sesiones/renovaciones` | Anónimo | Renueva el access token |
| `GET MIGASOFT/sesiones/actual` | Token | Usuario de la sesión y sus permisos |
| `DELETE MIGASOFT/sesiones/actual` | Token | Logout |
| `GET MIGASOFT/usuarios/actual/menu` | Token | Menú del usuario |
| `PUT MIGASOFT/usuarios/actual/clave` | Token | Cambia la propia clave |
| `GET MIGASOFT/usuarios/{id}` | `USUARIOS_ADMINISTRAR` | Usuario con grupos y excepciones |
| `GET MIGASOFT/usuarios/buscar?q=&limite=` | `USUARIOS_ADMINISTRAR` | Busca por usuario, nombre o apellido |
| `GET MIGASOFT/usuarios/{id}/permisos` | `USUARIOS_ADMINISTRAR` | Cada permiso: si lo tiene y de dónde le viene |
| `POST MIGASOFT/usuarios` | `USUARIOS_ADMINISTRAR` | Alta (sin clave) |
| `PUT MIGASOFT/usuarios/{id}` | `USUARIOS_ADMINISTRAR` | Modificación |
| `DELETE MIGASOFT/usuarios/{id}?rowVersion=` | `USUARIOS_ADMINISTRAR` | Baja lógica y cierre de sesiones |
| `POST MIGASOFT/usuarios/{id}/reseteos-clave` | `USUARIOS_ADMINISTRAR` | Clave temporal, desbloqueo y cierre de sesiones |
| `DELETE MIGASOFT/usuarios/{id}/sesiones` | `USUARIOS_ADMINISTRAR` | Cierra todas sus sesiones sin tocar la clave |
| `GET MIGASOFT/grupos` | `USUARIOS_ADMINISTRAR` | Grupos activos e inactivos |
| `GET MIGASOFT/grupos/{id}` | `USUARIOS_ADMINISTRAR` | Grupo con permisos y cantidad de usuarios |
| `POST MIGASOFT/grupos` | `USUARIOS_ADMINISTRAR` | Alta |
| `PUT MIGASOFT/grupos/{id}` | `USUARIOS_ADMINISTRAR` | Modificación |
| `DELETE MIGASOFT/grupos/{id}?rowVersion=` | `USUARIOS_ADMINISTRAR` | Baja lógica (sin usuarios) |
| `GET MIGASOFT/permisos` | `USUARIOS_ADMINISTRAR` | Catálogo de permisos |

## Pendiente

MFA (TOTP) para quien tenga `USUARIOS_ADMINISTRAR`, antes de producción. Decidido, sin empezar.
