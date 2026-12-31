# Cuentas corrientes

La deuda de los clientes: cuentas por moneda, quién puede comprar con cada una (autorizados) y cuánto debe cada uno.
Este módulo conoce al cliente **solo por su `ClienteId`**: nunca referencia a `BizClientes`.

## Conceptos

| Concepto | Qué es |
|---|---|
| Cuenta corriente | Una por cliente **y moneda**. Su dueño es el **titular**. Tiene límite de crédito opcional y `rowVersion` |
| Autorizado | Un cliente registrado que compra con la cuenta de otro. Es el deudor de lo que compra; el titular **responde** por esa deuda |
| Comprobante a cuenta | `ClienteId` = quien compró (a su nombre sale la factura); `ClienteCuentaCorrienteId` = la cuenta que responde |
| Deuda del autorizado | Cuotas sin cancelar de los comprobantes de esa cuenta con su `ClienteId` |
| Deuda del titular | **Toda** la cuenta: la suya y la de sus autorizados |

Un recibo del titular puede cancelar cuotas de un autorizado.

## Reglas

| Regla | Error |
|---|---|
| Una sola cuenta por cliente y moneda | `CCT_CUENTA_DUPLICADA` |
| El titular no puede ser autorizado de su propia cuenta | `CCT_AUTORIZADO_ES_TITULAR` |
| Un cliente se autoriza una sola vez por cuenta | `CCT_AUTORIZADO_DUPLICADO` |
| No se desvincula a un autorizado con deuda propia en la cuenta | `CCT_AUTORIZADO_CON_DEUDA` |
| Sí se lo puede **suspender** (`activo = false`), aunque tenga deuda | — |
| No se da de baja una cuenta con deuda pendiente | `CCT_TIENE_DEUDA` |
| El consumidor final no tiene cuenta ni se lo autoriza | `CCT_CONSUMIDOR_FINAL` |
| El límite de crédito, si viene, es mayor o igual a 0 | 400 `GEN_SOLICITUD_INVALIDA` |
| Toda referencia (cliente, moneda) existe | `CCT_REFERENCIA_INEXISTENTE` |

> Pendiente para Facturación: un comprobante a cuenta corriente solo se va a poder emitir si su `ClienteId` es el
> titular o un autorizado **vigente y activo** de esa cuenta. Todavía no hay código que lo aplique.

## Flujo típico del alta

1. `GET MIGASOFT/cuentas-corrientes/clientes-sin-cuenta?monedaId=&q=&limite=` alimenta el selector de titular: solo
   muestra clientes que todavía no tienen cuenta en esa moneda.
2. `POST MIGASOFT/cuentas-corrientes` crea la cuenta.
3. `POST MIGASOFT/cuentas-corrientes/{cuentaId}/autorizados` suma autorizados (el cliente se elige con la búsqueda de
   clientes).

El alta de un cliente también puede crear su cuenta en el mismo request (ver [Clientes](Clientes.md)).

## Endpoints

| Método y ruta | Permiso | Qué hace |
|---|---|---|
| `GET MIGASOFT/cuentas-corrientes/{id}` | `CUENTAS_CORRIENTES_VER` | Una cuenta |
| `GET MIGASOFT/clientes/{clienteId}/cuentas-corrientes` | `CUENTAS_CORRIENTES_VER` | Cuentas vigentes de un cliente |
| `GET MIGASOFT/cuentas-corrientes/buscar?q=&limite=&monedaId=` | `CUENTAS_CORRIENTES_VER` | Busca por datos del titular |
| `GET MIGASOFT/cuentas-corrientes/clientes-sin-cuenta?monedaId=&q=&limite=` | `CUENTAS_CORRIENTES_VER` | Clientes sin cuenta en esa moneda |
| `POST MIGASOFT/cuentas-corrientes` | `CUENTAS_CORRIENTES_ALTA` | Alta |
| `PUT MIGASOFT/cuentas-corrientes/{id}` | `CUENTAS_CORRIENTES_MODIFICAR` | Modificación |
| `DELETE MIGASOFT/cuentas-corrientes/{id}?rowVersion=` | `CUENTAS_CORRIENTES_BAJA` | Baja lógica (sin deuda) |
| `GET MIGASOFT/cuentas-corrientes/{cuentaId}/autorizados` | `CUENTAS_CORRIENTES_VER` | Autorizados vigentes con lo que adeuda cada uno |
| `GET MIGASOFT/cuentas-corrientes/{cuentaId}/autorizados/{id}` | `CUENTAS_CORRIENTES_VER` | Un autorizado con su deuda |
| `POST MIGASOFT/cuentas-corrientes/{cuentaId}/autorizados` | `CUENTAS_CORRIENTES_ALTA` | Autoriza a un cliente |
| `PUT MIGASOFT/cuentas-corrientes/{cuentaId}/autorizados/{id}` | `CUENTAS_CORRIENTES_MODIFICAR` | Observaciones o suspensión |
| `DELETE MIGASOFT/cuentas-corrientes/{cuentaId}/autorizados/{id}?rowVersion=` | `CUENTAS_CORRIENTES_BAJA` | Desvincula (sin deuda propia) |
