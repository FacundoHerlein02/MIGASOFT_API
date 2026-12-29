# 4. Quickstart: login y alta de un cliente

De cero a un cliente dado de alta, con `curl` contra la API en desarrollo. Si preferís Swagger, los pasos son los mismos
(`https://localhost:7137/swagger`).

## Antes de empezar

- [ ] La API corre: `dotnet run --project Source/ApiWeb/ApiWeb/ApiWeb.csproj` (ver [Introducción](01_Introduccion.md)).
- [ ] Tenés un usuario con clave definitiva y los permisos `CLIENTES_ALTA` y `CLIENTES_VER`. Si recién creaste el
  administrador con `crear-admin`, primero cambiá la clave temporal (paso 2).

## 1. Iniciar sesión

```bash
curl -k -X POST https://localhost:7137/MIGASOFT/sesiones \
  -H "Content-Type: application/json" \
  -d '{ "nombreUsuario": "admin", "clave": "la clave temporal o la tuya", "cliente": "curl" }'
```

Respuesta **201**. Guardá `data.accessToken` y `data.refreshToken`:

```bash
TOKEN="eyJhbGciOi..."
```

Si `data.usuario.debeCambiarClave` es `true`, seguí con el paso 2; si no, saltá al 3.

## 2. Cambiar la clave temporal (solo la primera vez)

```bash
curl -k -X PUT https://localhost:7137/MIGASOFT/usuarios/actual/clave \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{ "claveActual": "la clave temporal", "claveNueva": "una clave de al menos diez" }'
```

La respuesta trae un **`accessToken` nuevo**: el anterior ya no vale. Reemplazá `TOKEN` por `data.accessToken`.

## 3. Dar de alta un cliente

```bash
curl -k -X POST https://localhost:7137/MIGASOFT/clientes \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{
    "codigo": "C0001",
    "cuit": "20123456786",
    "razonSocial": "Almacén Don Pepe",
    "categoriaIVAId": 1,
    "direcciones": [
      { "tipoDireccionId": 1, "calle": "San Martín", "numero": "1200", "codigoPostal": "5000",
        "localidadId": 1, "esPrincipal": true }
    ],
    "contactos": [
      { "tipoContactoId": 1, "valor": "pepe@almacen.com", "esPrincipal": true }
    ],
    "cuentaCorriente": { "monedaId": 1, "limiteCredito": 500000 }
  }'
```

> Los ids salen de los [catálogos](Modulos/Catalogos.md#endpoints): `GET MIGASOFT/categorias-iva`, `tipos-direccion`,
> `tipos-contacto`, `monedas` y `provincias/{id}/localidades`. Las localidades no traen datos iniciales: la primera se
> carga con `POST MIGASOFT/localidades`. Un id inexistente responde 400 `CLI_REFERENCIA_INEXISTENTE`.

Respuesta **201**, con el header `Location: .../MIGASOFT/clientes/15` y el cliente creado en `data`:

```json
{ "isSuccess": true, "message": "Cliente creado.", "data": { "id": 15, "codigo": "C0001", "...": "..." }, "errors": null }
```

En la misma transacción quedaron grabados el cliente, su dirección, su contacto y su cuenta corriente en la moneda
elegida. Si algo falla, no queda nada.

## 4. Leer la ficha

```bash
curl -k https://localhost:7137/MIGASOFT/clientes/15 -H "Authorization: Bearer $TOKEN"
```

Trae direcciones, contactos, cuentas corrientes y la `rowVersion` que vas a necesitar para modificarlo o darlo de baja
(ver [Concurrencia](03_Convenciones.md#concurrencia-optimista-rowversion)).

## 5. Cerrar la sesión

```bash
curl -k -X DELETE https://localhost:7137/MIGASOFT/sesiones/actual -H "Authorization: Bearer $TOKEN"
```

## Si algo sale mal

| Ves | Significa | Hacé |
|---|---|---|
| 401 `SEG_CREDENCIALES_INVALIDAS` | Usuario o clave mal, o usuario sin clave | Revisá los datos; un usuario nuevo necesita un reseteo |
| 401 `SEG_SESION_INVALIDA` | El token venció (15 min) | Renová con `POST MIGASOFT/sesiones/renovaciones` |
| 403 `SEG_DEBE_CAMBIAR_CLAVE` | Clave temporal | Paso 2 |
| 403 `SEG_SIN_PERMISO` | Falta `CLIENTES_ALTA` | Pedí el permiso a un administrador |
| 400 `GEN_SOLICITUD_INVALIDA` | Un campo mal o faltante | Mirá `errors[].field` |
| 409 `CLI_CUIT_DUPLICADO` / `CLI_CODIGO_DUPLICADO` | Ya existe | Cambiá el CUIT o el código |

Siguiente: [Referencia de endpoints](05_Referencia_de_endpoints.md).
