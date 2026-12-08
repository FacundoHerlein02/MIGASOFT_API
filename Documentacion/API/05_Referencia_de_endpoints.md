# 5. Referencia de endpoints

La referencia **no se escribe a mano**: la genera el código (Swashbuckle) y es la única fuente de verdad de rutas,
parámetros, requests, DTOs y permisos.

## Dónde verla

| Qué | Dónde |
|---|---|
| Swagger UI (Development) | `https://localhost:7137/swagger` |
| Documento OpenAPI | `https://localhost:7137/swagger/v1/swagger.json` |
| Foto aprobada del contrato | `Source/Tests/TestsIntegracion/Contrato/ContratoApi.aprobado.json` |

La foto aprobada sirve para leer el contrato sin levantar la API, y para comparar en un diff qué cambió.

## De dónde sale cada parte

| En Swagger ves | Sale de |
|---|---|
| Descripción de la acción | El `/// <summary>` de la acción en el controller |
| Descripción de un parámetro | El `<param>` de la acción |
| Descripción de un campo | El `/// <summary>` de la propiedad en el request o el DTO |
| `operationId` | El `Name` del atributo `[HttpGet(..., Name = "GetCliente")]` |
| Candado de autenticación | Toda la API exige token; las acciones `[AllowAnonymous]` lo anulan (`security: []`) |

Para mejorar la referencia, mejorá esos comentarios en el código: no la copies a un `.md`.

## Cómo encontrar un endpoint

1. Buscá el módulo en [Modulos/README.md](Modulos/README.md): cada doc de módulo tiene un índice corto de sus rutas
   con el permiso que exigen.
2. Abrí la ruta en Swagger para ver el request y la respuesta exactos.

## Cuando cambiás un endpoint

- [ ] El `summary` de la acción y de los campos nuevos está escrito.
- [ ] Corriste los tests y aprobaste la foto nueva si el contrato cambió a propósito.
- [ ] Actualizaste el índice del doc del módulo y el [Changelog](07_Changelog.md).
- [ ] Si agregaste un código de error, está en [Códigos de error](06_Codigos_de_error.md).
- [ ] Avisaste a la UI si renombraste o quitaste un campo.
