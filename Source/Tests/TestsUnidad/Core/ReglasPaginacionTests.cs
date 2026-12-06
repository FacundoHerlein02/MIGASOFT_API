using BizCore.Paginacion;

namespace TestsUnidad.Core;

/// <summary>La página arranca en 1 y trae de 1 a 200 filas.</summary>
public class ReglasPaginacionTests
{
    [Theory]
    [InlineData(1, 1, true)]
    [InlineData(3, 200, true)]
    [InlineData(0, 50, false)]
    [InlineData(1, 0, false)]
    [InlineData(1, 201, false)]
    public void Valida_numero_y_tamanio(int numero, int tamanio, bool esValida) =>
        ReglasPaginacion.EsValida(numero, tamanio).ShouldBe(esValida);

    [Fact]
    public void El_salteo_deja_atras_las_paginas_anteriores() =>
        ReglasPaginacion.Salteo(3, 50).ShouldBe(100);
}
