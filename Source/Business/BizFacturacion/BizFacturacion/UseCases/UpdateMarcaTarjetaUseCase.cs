using BizCore.Results;
using BizFacturacion.Commands;
using BizFacturacion.Entities;
using BizFacturacion.Interfaces;

namespace BizFacturacion.UseCases;

/// <summary>Modificación de una marca de tarjeta. Desactivarla deja de ofrecer también sus planes, sin tocarlos.</summary>
public class UpdateMarcaTarjetaUseCase(IMarcaTarjetaRepository marcas)
{
    public async Task<Result<MarcaTarjeta>> ExecuteAsync(ModificacionMarcaTarjetaCommand comando, CancellationToken ct)
    {
        // Se chequea antes que la descripción para distinguir 404 (no existe) de 409 (repetida).
        var actual = await marcas.GetByIdAsync(comando.Id, ct);
        if (!actual.IsSuccess)
            return actual;

        var descripcion = comando.Descripcion.Trim();
        return await marcas.ExisteDescripcionAsync(descripcion, comando.Id, ct)
            ? Result<MarcaTarjeta>.Failure(Errors.Facturacion.MarcaTarjetaEnUso)
            : await marcas.UpdateAsync(new MarcaTarjeta
            {
                Id = comando.Id,
                Descripcion = descripcion,
                Activo = comando.Activo,
                UpdatedUserId = comando.UserId,
                RowVersion = comando.RowVersion
            }, ct);
    }
}
