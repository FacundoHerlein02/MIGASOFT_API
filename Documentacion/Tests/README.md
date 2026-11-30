# Tests automáticos de MIGASOFT_API

Los tests son programas que usan la API como lo haría la UI y comprueban que responda lo que tiene que responder.
Si alguien rompe algo que antes andaba, un test se pone en rojo y avisa antes de que llegue a producción.

## Camino rápido

1. Abrí la carpeta `MIGASOFT_API\Source\Tests` y hacé **doble clic en `CorrerTests.cmd`**.
2. Esperá a que termine (menos de un minuto).
3. Mirá el final:
   - `TODO OK: los tests pasaron.` → está todo bien.
   - `HAY TESTS EN ROJO` → algo se rompió. Seguí [Cómo correr los tests](01_Como_correr_los_tests.md#si-algo-sale-en-rojo).

> Requisito: el SQL Server de desarrollo tiene que estar prendido (los tests de integración usan la base `MIGASOFT_Tests`,
> que se crea sola). Tu base `MIGASOFT` **nunca** se toca.

## Qué hay en esta carpeta

| Documento | Para quién | Qué cuenta |
|---|---|---|
| [01 — Cómo correr los tests](01_Como_correr_los_tests.md) | Cualquiera | Doble clic, Visual Studio, línea de comandos y qué hacer si algo falla |
| [02 — Las herramientas, en palabras simples](02_Herramientas.md) | Cualquiera | Qué hace cada herramienta y por qué está |
| [03 — Cómo están armados](03_Como_estan_armados.md) | Quien programa (persona o agente) | Proyectos, base de tests, cómo agregar o actualizar un test |
| [04 — MARS y savepoints](04_MARS_y_savepoints.md) | Quien configura la conexión | Un ajuste de la connection string que conviene revisar |

## Qué cubren hoy

| Área | Unidad | Integración |
|---|---|---|
| Núcleo (`Result`, `Notificacion`, CUIT) | ✅ | — |
| Clientes (alta, modificación, baja, consultas) | ✅ | ✅ |
| Cuentas corrientes (ABM, consultas, edición desde el cliente) | ✅ | ✅ |
| Envases (ABM, kardex, stock, saldo del cliente) | ✅ | ✅ |
| Reglas de arquitectura (Clean Architecture) | — | ✅ (proyecto propio) |
| Contrato de la API (lo que ve la UI) | — | ✅ |
