# MARS y savepoints

**Resumen:** la connection string de desarrollo tiene `MultipleActiveResultSets=true` (MARS). Con eso, EF Core apaga
los *savepoints*. **Hoy no rompe nada**, porque el `UnitOfWork` siempre deshace la transacción entera ante un error.
Pero es una trampa a futuro, y la API no necesita MARS. **Recomendación: sacarlo de la connection string.**

## Los dos conceptos

| Concepto | Qué es | Analogía |
|---|---|---|
| **MARS** | Permite tener varias consultas abiertas a la vez sobre la misma conexión (leer filas de una mientras se ejecuta otra). | Una línea de teléfono donde podés tener varias llamadas en espera al mismo tiempo. |
| **Savepoint** | Un "punto de guardado" dentro de una transacción. Si algo falla, se vuelve a ese punto sin perder la transacción entera. | El "guardar partida" de un juego: si perdés, volvés al último punto, no al principio. |

## Qué hace EF Core

Cuando el código abre una transacción (como `UnitOfWork.ExecuteInTransactionAsync`) y llama a `SaveChanges`, EF Core:

1. Crea un savepoint antes de escribir.
2. Si `SaveChanges` falla a mitad de camino, vuelve al savepoint: la transacción queda limpia, como antes del intento.

SQL Server **no permite savepoints con MARS**, así que EF los apaga y avisa en el log:

```
Savepoints are disabled because Multiple Active Result Sets (MARS) is enabled.
```

Sin savepoint, si un `SaveChanges` falla a mitad de un lote (por ejemplo, insertó 2 de 3 filas), esas 2 filas
quedan **dentro de la transacción**.

## Qué afecta hoy: nada en la práctica

| Lugar | Qué pasa ante un error | ¿Queda algo a medias? |
|---|---|---|
| `UnitOfWork` (alta, modificación y baja de clientes y cuentas) | No hace commit: el rollback descarta toda la transacción | No |
| `EnvaseKardexRepository` (movimientos de envases) | Sale sin commit: el rollback descarta todo | No |

Los tests lo comprueban: por ejemplo `Devolver_mas_de_lo_que_adeuda_devuelve_422_y_deshace_tambien_el_stock`.

## Cuándo mordería

El día que alguien escriba código que **atrape el error de un `SaveChanges` y siga adelante con la misma
transacción**. Por ejemplo, "si el código está repetido, probá con otro y seguí". Sin savepoint, las filas del intento
fallido podrían terminar en el commit y quedaría basura guardada sin que nadie se entere.

Además, MARS tiene un costo de rendimiento en cada conexión, y no aporta nada si nadie lo usa.

## ¿La API necesita MARS?

No. Evidencia: con `MultipleActiveResultSets=False`, toda la suite de integración pasa y el aviso desaparece.
La API no abre dos lecturas a la vez sobre la misma conexión.

## Cómo sacarlo

La connection string **no está en el repo**. Hay que cambiarla donde vive:

| Ambiente | Dónde | Cambio |
|---|---|---|
| Desarrollo | user-secrets de ApiWeb | Ver el comando de abajo |
| Servidores | Variable de entorno `ConnectionStrings__DefaultConnection` | Quitar `MultipleActiveResultSets=true;` |

**Antes de correrlo, reemplazá `<servidor>` por tu instancia de SQL Server** (por ejemplo `.\SQLEXPRESS`). El comando
responde `Successfully saved` igual si te olvidás, y la API no conecta.

```powershell
# Es tu misma connection string, sin MultipleActiveResultSets.
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=<servidor>;Database=MIGASOFT;Trusted_Connection=True;TrustServerCertificate=True" --project Source/ApiWeb/ApiWeb/ApiWeb.csproj
```

Para verificarlo, levantá la API y abrí `https://localhost:7137/health`: tiene que responder `Healthy`. Después corré
`Source/Tests/CorrerTests.cmd`: la base de tests usa la misma connection string, así que también deja de usar MARS.
