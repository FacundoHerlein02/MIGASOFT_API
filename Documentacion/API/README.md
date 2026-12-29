# Documentación de la API de MIGASOFT

Guía para desarrolladores que consumen o mantienen la API: cómo entrar, cómo se habla con ella y qué hace cada módulo.
La **referencia de endpoints** (rutas, parámetros, requests y DTOs) no está acá: sale del OpenAPI que genera el código.

## Por dónde empezar

1. [Introducción](01_Introduccion.md): qué es la API y dónde corre.
2. [Autenticación](02_Autenticacion.md): cómo conseguir el token y mandarlo.
3. [Convenciones](03_Convenciones.md): JSON, fechas, búsquedas, paginación, concurrencia y formato de errores.
4. [Quickstart](04_Quickstart.md): login y alta de un cliente, de punta a punta.
5. [Referencia de endpoints](05_Referencia_de_endpoints.md): dónde está el OpenAPI y cómo leerlo.
6. [Códigos de error](06_Codigos_de_error.md): todos los códigos de negocio y qué significan.
7. [Changelog](07_Changelog.md): qué cambió y cuándo.

## Módulos

| Módulo | Qué resuelve | Doc |
|---|---|---|
| Seguridad | Login, sesiones, usuarios, grupos, permisos y menú | [Seguridad](Modulos/Seguridad.md) |
| Clientes | Ficha del cliente: direcciones y contactos | [Clientes](Modulos/Clientes.md) |
| Cuentas corrientes | Cuentas, titulares, autorizados y deuda | [Cuentas corrientes](Modulos/CuentasCorrientes.md) |
| Artículos y stock | Artículos, códigos de barras, stock por sucursal, ajustes y transferencias | [Artículos](Modulos/Articulos.md) |
| Documentos | Identidad y numeración de todo documento | [Documentos](Modulos/Documentos.md) |
| Envases | Envases retornables: stock, kardex y deuda de envases del cliente | [Envases](Modulos/Envases.md) |
| Listas de precio | Listas, precios por artículo y qué precio paga cada cliente | [Listas de precio](Modulos/ListasPrecio.md) |
| Catálogos | Tablas de referencia (monedas, IVA, tipos, unidades) y ABM de sucursales y localidades | [Catálogos](Modulos/Catalogos.md) |

El mapa de módulos, cómo dependen entre sí y los que todavía no tienen endpoints está en [Modulos/README.md](Modulos/README.md).

## Qué mantener a mano y qué no

| Sección | Fuente de verdad | Se mantiene |
|---|---|---|
| 1 a 4, 6, 7 y módulos | Estos archivos | A mano, en el mismo cambio que el código |
| 5. Referencia de endpoints | `swagger/v1/swagger.json`, generado por el código | Nunca a mano |
| Códigos de error | `Source/Business/BizCore/BizCore/Results/Errors.cs` | El doc 06 se actualiza cuando se agrega un código |

Otras guías del repo: qué falta y en qué orden en la [hoja de ruta](../../HOJA_DE_RUTA.md), los tests en [`../Tests/README.md`](../Tests/README.md) y las reglas para agentes en `AGENTS.md`.
