using ApiWeb.Contracts.Impuestos;
using BizImpuestos.Entities;

namespace ApiWeb.Presenters.Impuestos;

/// <summary>Traduce las alícuotas de IVA al contrato JSON. El código de ARCA no se expone: lo usa Facturación.</summary>
public static class AlicuotaIvaPresenter
{
    public static IReadOnlyList<AlicuotaIvaDTO> PresentLista(IReadOnlyList<AlicuotaIVA> alicuotas) =>
        [.. alicuotas.Select(a => new AlicuotaIvaDTO { Id = a.Id, Descripcion = a.Descripcion, Alicuota = a.Alicuota })];
}
