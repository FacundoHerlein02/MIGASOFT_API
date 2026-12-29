using BizListaPrecio.Domain;

namespace TestsUnidad.ListasPrecio;

/// <summary>Qué lista se usa en una venta: la elegida si es del cliente, la única que tiene, o ninguna. Nunca se adivina.</summary>
public class ReglasListaPrecioTests
{
    [Theory]
    [InlineData(new int[0], null, null)]
    [InlineData(new[] { 5 }, null, 5)]
    [InlineData(new[] { 5 }, 5, 5)]
    [InlineData(new[] { 5, 8 }, 8, 8)]
    public void Elige(int[] disponibles, int? elegida, int? esperada)
    {
        var resultado = ReglasListaPrecio.Elegir(disponibles, elegida);

        resultado.IsSuccess.ShouldBeTrue();
        resultado.Value.ShouldBe(esperada);
    }

    [Theory]
    [InlineData(new[] { 5, 8 }, null, "LPR_LISTA_REQUERIDA")]
    [InlineData(new[] { 5, 8 }, 9, "LPR_LISTA_NO_DISPONIBLE")]
    [InlineData(new[] { 5 }, 9, "LPR_LISTA_NO_DISPONIBLE")]
    [InlineData(new int[0], 9, "LPR_LISTA_NO_DISPONIBLE")]
    public void Rechaza(int[] disponibles, int? elegida, string error) =>
        ReglasListaPrecio.Elegir(disponibles, elegida).Errors.Single().Code.ShouldBe(error);
}
