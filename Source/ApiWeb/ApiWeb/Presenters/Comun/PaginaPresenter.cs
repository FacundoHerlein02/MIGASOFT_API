using ApiWeb.Contracts.Comun;
using BizCore.Paginacion;

namespace ApiWeb.Presenters.Comun;

/// <summary>Traduce una página del dominio al contrato, presentando cada fila con la función que se le pase.</summary>
public static class PaginaPresenter
{
    public static PaginaDTO<TDto> Present<T, TDto>(Pagina<T> pagina, Func<T, TDto> presentar) => new()
    {
        Items = [.. pagina.Items.Select(presentar)],
        Pagina = pagina.NumeroPagina,
        Tamanio = pagina.TamanioPagina,
        Total = pagina.Total
    };
}
