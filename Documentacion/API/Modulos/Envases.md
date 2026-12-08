# Envases

Envases retornables (cajones, bidones…): su stock por sucursal, el kardex de movimientos y cuántos envases adeuda cada
cliente. Cada movimiento actualiza el stock y, si tiene cliente, su saldo, en la misma transacción.

## Conceptos

| Concepto | Qué es |
|---|---|
| Envase | Código y descripción. El código no se repite entre envases vigentes. Tiene `rowVersion` |
| Stock de envases | Cantidad por envase y sucursal (`EnvaseStock`) |
| Saldo del cliente | Envases que el cliente adeuda (`ClienteEnvaseSaldo`) |
| Kardex | Historial de movimientos (`EnvaseKardex`), solo inserción |
| Tipo de movimiento | Catálogo de sistema con su **impacto**: `S` o `R` (solo por script) |
| Ajuste | Un movimiento sin cliente (`clienteId` null o 0): mueve stock, no toca ningún saldo |

### Impacto

| Impacto | Stock de la sucursal | Deuda del cliente | Ejemplo |
|---|---|---|---|
| `S` (suma) | Sube | Baja | El cliente devuelve envases |
| `R` (resta) | Baja | Sube | El cliente se lleva envases |

## Reglas

| Regla | Error |
|---|---|
| El stock nunca queda negativo | `ENV_STOCK_INSUFICIENTE`, `ENV_STOCK_NEGATIVO` |
| El cliente nunca queda con envases a favor | `ENV_SALDO_A_FAVOR`, `ENV_CLIENTE_NO_ADEUDA` |
| `cantidad > 0` (FluentValidation y un `CHECK` en SQL) | 400 `GEN_SOLICITUD_INVALIDA` |
| El tipo de movimiento existe y tiene un impacto válido | `ENV_TIPO_MOV_NO_ENCONTRADO`, `ENV_TIPO_MOV_IMPACTO_INVALIDO` |
| Envase, sucursal y cliente existen y están vigentes | `ENV_REFERENCIA_INEXISTENTE` |
| Código de envase único entre vigentes | `ENV_CODIGO_DUPLICADO` |
| No se da de baja con stock o si algún cliente lo adeuda | `ENV_CON_STOCK`, `ENV_ADEUDADO_POR_CLIENTES` |

## Cómo se registra un lote

`POST MIGASOFT/envases/movimientos` recibe una lista de movimientos que se graba **entera o nada**:

1. El caso de uso valida cada tipo de movimiento y su impacto.
2. El repositorio, en una transacción, escribe el kardex y aplica los saldos con `UPDATE ... WHERE` atómicos: el
   chequeo de "no negativo" lo hace la base, así resiste dos movimientos simultáneos.
3. El repositorio informa qué pasó y el caso de uso decide qué error devolver.

## Endpoints

| Método y ruta | Permiso | Qué hace |
|---|---|---|
| `GET MIGASOFT/envases/{id}` | `ENVASES_VER` | Un envase vigente |
| `GET MIGASOFT/envases` | `ENVASES_VER` | Todos los vigentes (sin paginar: deuda conocida) |
| `GET MIGASOFT/envases/buscar?q=&limite=` | `ENVASES_VER` | Busca por código o descripción |
| `GET MIGASOFT/envases/stock?envaseId=` | `ENVASES_VER` | Stock por sucursal |
| `POST MIGASOFT/envases` | `ENVASES_ALTA` | Alta |
| `PUT MIGASOFT/envases/{id}` | `ENVASES_MODIFICAR` | Modifica código y descripción |
| `DELETE MIGASOFT/envases/{id}?rowVersion=` | `ENVASES_BAJA` | Baja lógica |
| `GET MIGASOFT/envases/movimientos/{id}` | `ENVASES_VER` | Un movimiento |
| `GET MIGASOFT/envases/movimientos?clienteId=` | `ENVASES_VER` | Movimientos con detalle de envase, sucursal y cliente (sin paginar: deuda conocida) |
| `GET MIGASOFT/clientes/{clienteId}/movimientos-envases` | `ENVASES_VER` | Movimientos de un cliente |
| `POST MIGASOFT/envases/movimientos` | `ENVASES_MOVIMIENTOS` | Registra un lote de movimientos |
| `GET MIGASOFT/envases/tipos-movimiento` | Token | Tipos de movimiento vigentes |
| `GET MIGASOFT/envases/tipos-movimiento/{codigo}` | Token | Un tipo de movimiento |
