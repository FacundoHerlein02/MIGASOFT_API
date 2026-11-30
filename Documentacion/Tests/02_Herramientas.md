# Las herramientas, en palabras simples

Una analogía para todo el documento: la API es un edificio. Los tests son los inspectores que lo recorren
para comprobar que cada cosa funcione como dice el plano.

## Las que usamos

| Herramienta | Qué hace, en simple | Analogía | Dónde se usa |
|---|---|---|---|
| **xUnit** | Es el "motor": encuentra los tests, los corre uno por uno y anota cuáles pasaron y cuáles fallaron. | El jefe de inspectores que reparte las tareas y junta los informes. | Los tres proyectos |
| **Shouldly** | Sirve para escribir las comprobaciones de forma legible: `resultado.ShouldBe(409)` ("el resultado debería ser 409"). Si no coincide, explica claro qué esperaba y qué encontró. | La planilla del inspector: "esperaba X, encontré Y". | Los tres proyectos |
| **NSubstitute** | Crea "dobles de prueba": objetos falsos que reemplazan a la base de datos para probar una regla sola, sin depender de nada más. Se les dice qué responder ("este cliente existe") y después se pregunta qué se les pidió. | Un simulador de vuelo: el piloto practica sin un avión de verdad. | `TestsUnidad` |
| **Mvc.Testing** (`WebApplicationFactory`) | Levanta la API real dentro del test, sin abrir puertos ni navegador, y le manda pedidos HTTP como lo haría la UI. Pasa por todo: validaciones, casos de uso, base de datos y respuesta JSON. | Abrir el edificio entero y recorrerlo de verdad, en vez de mirar los planos. | `TestsIntegracion` |
| **Respawn** | Antes de cada test vacía los datos de la base `MIGASOFT_Tests` (deja las tablas y los catálogos fijos). Así cada test arranca de cero y no lo afecta lo que dejó el anterior. | Limpiar el escenario entre función y función. | `TestsIntegracion` |
| **ArchUnitNET** | Revisa el código compilado y comprueba reglas de diseño: por ejemplo, que el dominio no use la base de datos o que un controller no hable directo con un repositorio. | El inspector de obra que verifica que cada pared esté donde dice el plano. | `TestsArquitectura` |

Además hay dos piezas hechas en casa, sin librerías:

| Pieza | Qué hace |
|---|---|
| **Armado de la base de tests** | Crea `MIGASOFT_Tests` con los mismos scripts de `DataBase/Tablas`. Si un script cambia, la recrea sola. |
| **Foto del contrato** | Guarda una "foto" de todo lo que la API publica (rutas, campos de cada request y respuesta). Si algo cambia, avisa: la UI depende de esos nombres. |

## Los tres tipos de test

| Tipo | Qué prueba | Velocidad | Necesita la base |
|---|---|---|---|
| **Unidad** | Una regla o un caso de uso solo, con dobles en lugar de la base | Milisegundos | No |
| **Integración** | La API completa, de punta a punta, contra una base real de tests | Décimas de segundo | Sí (`MIGASOFT_Tests`) |
| **Arquitectura** | Que el código respete Clean Architecture | Segundos | No |

## Las que evaluamos y no usamos

| Herramienta | Por qué no |
|---|---|
| Testcontainers | Necesita Docker. Se reemplazó por una base de tests en el SQL Server local. |
| Verify | Para compilar exige licencia paga o declarar una exención. La foto del contrato se hizo en casa. |
| FluentAssertions | Desde la versión 8 tiene licencia comercial. Shouldly hace lo mismo y es gratis. |
| Moq | Funciona, pero NSubstitute es más simple de leer. |
| WireMock | Sirve para simular servicios externos (por ejemplo AFIP). Todavía no hay ninguno. |
| k6, Pact, Stryker, Bogus | Carga, contratos entre servicios, calidad de los tests y datos falsos: no hacen falta todavía. |
