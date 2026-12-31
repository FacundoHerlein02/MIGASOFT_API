# Clientes

La ficha del cliente: datos fiscales, direcciones y contactos. El alta puede crear además su cuenta corriente, en la
misma transacción. La deuda en sí vive en [Cuentas corrientes](CuentasCorrientes.md).

## Conceptos

| Concepto | Qué es |
|---|---|
| Cliente | Raíz del agregado. `Codigo` y `CUIT` únicos. Tiene `rowVersion` |
| Dirección | Al menos una. Una sola **principal** (p. ej. la fiscal); las demás son secundarias (entregas, respaldo) |
| Contacto | Email, teléfono, web… Uno principal **por tipo**. El valor se valida con el formato de su tipo |
| Tipo de dirección / contacto | Catálogos sembrados por script (`TipoDireccion`, `TipoContacto`). Se consultan en [Catálogos](Catalogos.md) |

## Reglas

| Regla | Error |
|---|---|
| Al menos una dirección | `CLI_DIRECCION_REQUERIDA` |
| Una sola dirección principal. Si no se marca ninguna, se marca la primera | `CLI_DIRECCION_PRINCIPAL_DUPLICADA` |
| Un contacto principal por tipo. Si no se marca ninguno, se marca el primero | `CLI_CONTACTO_PRINCIPAL_DUPLICADO` |
| El valor del contacto cumple el formato del tipo (`EMAIL`, `TELEFONO`…) | `CLI_CONTACTO_INVALIDO` |
| Código y CUIT no se repiten. Entre consumidores finales el CUIT sí: todos llevan el de la empresa | `CLI_CODIGO_DUPLICADO`, `CLI_CUIT_DUPLICADO` |
| Toda referencia (categoría IVA, localidad, tipos) existe | `CLI_REFERENCIA_INEXISTENTE` |
| En el PUT, cada `id` de dirección o contacto pertenece al cliente y no se repite | `CLI_FILA_INVALIDA` |
| No se da de baja si adeuda envases | `CLI_ADEUDA_ENVASES` |
| No se da de baja con deuda propia ni de sus autorizados en cuenta corriente | `CLI_DEUDA_CUENTA_CORRIENTE` |
| Un consumidor final es de categoría `CF` | `CLI_CONSUMIDOR_FINAL_CATEGORIA` |
| El consumidor final no tiene cuenta corriente ni es autorizado de otra: no se sabe a quién reclamarle | `CLI_CONSUMIDOR_FINAL_CON_CUENTA` |
| Mientras una sucursal vigente lo use, un consumidor final no se da de baja, ni se desactiva, ni se desmarca | `CLI_CONSUMIDOR_FINAL_DE_SUCURSAL` |

Las validaciones independientes se acumulan: un alta con tres problemas devuelve los tres errores juntos.

## El cliente consumidor final

Es el cliente fijo para venderle a quien no da sus datos. Se carga como cualquier otro, con:

- `esConsumidorFinal: true` y la categoría de IVA Consumidor Final (`CF`).
- El CUIT de la empresa. Es solo interno: a ARCA se informa "sin identificar".

Después se le asigna a cada sucursal, en `clienteConsumidorFinalId` (ver [Catálogos](Catalogos.md#sucursales)). Se elige sin
configurar nada:

| Quiero | Qué cargo |
|---|---|
| Uno para todas las sucursales | Un cliente, asignado a todas |
| Uno por sucursal, para ver sus ventas por separado | Un cliente por sucursal, con distinto código y el mismo CUIT |
| Una mezcla | Las sucursales que comparten llevan el mismo cliente |

No es lo mismo que la categoría de IVA: una persona con su propio CUIT también puede ser de categoría Consumidor Final, y no lleva
esta marca.

Un `PUT` sin `esConsumidorFinal` no cambia la marca. Cómo se le vende: [Facturación](Facturacion.md#venta-a-consumidor-final).

## Cómo funciona la modificación

El `PUT` recibe **el estado final** del cliente con todas sus direcciones y contactos (ver
[Convenciones](../03_Convenciones.md#modificación-de-un-agregado-put-con-estado-final)). Como hay un índice único de
"principal", el repositorio graba en dos pasos dentro de la misma transacción: primero desmarca y da de baja, después
modifica e inserta. Toda modificación toca la fila del cliente, así que la `rowVersion` del cliente protege también a
sus hijos.

## Endpoints

| Método y ruta | Permiso | Qué hace |
|---|---|---|
| `GET MIGASOFT/clientes/{id}` | `CLIENTES_VER` | Ficha completa: direcciones, contactos y cuentas corrientes |
| `GET MIGASOFT/clientes/buscar?q=&limite=` | `CLIENTES_VER` | Busca vigentes por razón social o CUIT |
| `POST MIGASOFT/clientes` | `CLIENTES_ALTA` | Alta con direcciones, contactos y, opcional, cuenta corriente |
| `PUT MIGASOFT/clientes/{id}` | `CLIENTES_MODIFICAR` | Modificación con estado final |
| `DELETE MIGASOFT/clientes/{id}?rowVersion=` | `CLIENTES_BAJA` | Baja lógica |

Rutas hijas que viven en otros módulos: `GET MIGASOFT/clientes/{clienteId}/cuentas-corrientes`
([Cuentas corrientes](CuentasCorrientes.md)), `GET MIGASOFT/clientes/{clienteId}/listas-precio` y `.../precios`
([Listas de precio](ListasPrecio.md)) y `GET MIGASOFT/clientes/{clienteId}/movimientos-envases`
([Envases](Envases.md)).
