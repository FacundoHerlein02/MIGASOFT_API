using BizCore.Results;

namespace TestsUnidad.Core;

/// <summary>Result pattern, propagación de fallos y Notificacion (BizCore/Results).</summary>
public class ResultTests
{
    private static readonly AppError ErrorA = new(ErrorType.Validation, "PRB_A", "Error A");
    private static readonly AppError ErrorB = new(ErrorType.Conflict, "PRB_B", "Error B");

    [Fact]
    public void Success_no_tiene_errores()
    {
        var resultado = Result<int>.Success(5);

        resultado.IsSuccess.ShouldBeTrue();
        resultado.Errors.ShouldBeEmpty();
        resultado.Value.ShouldBe(5);
    }

    [Fact]
    public void Failure_guarda_los_errores_en_orden_y_el_primero_define_el_status()
    {
        var resultado = Result.Failure(ErrorA, ErrorB);

        resultado.IsSuccess.ShouldBeFalse();
        resultado.Errors.ShouldBe([ErrorA, ErrorB]);
        resultado.FirstError.ShouldBe(ErrorA);
    }

    [Fact]
    public void Failure_sin_errores_es_un_error_de_programacion()
    {
        Should.Throw<ArgumentException>(() => Result.Failure());
        Should.Throw<ArgumentException>(() => Result<int>.Failure());
    }

    [Fact]
    public void ToFailure_propaga_los_errores_a_otro_tipo()
    {
        var propagado = Result.Failure(ErrorA, ErrorB).ToFailure<string>();

        propagado.Errors.ShouldBe([ErrorA, ErrorB]);
        propagado.Value.ShouldBeNull();
    }

    [Fact]
    public void ToFailure_sobre_un_exito_lanza_excepcion() =>
        Should.Throw<ArgumentException>(() => Result.Success().ToFailure<string>());

    [Fact]
    public void Notificacion_acumula_errores_sueltos_y_de_otros_resultados()
    {
        var notificacion = new Notificacion();
        notificacion.TieneErrores.ShouldBeFalse();

        notificacion.Agregar(ErrorA);
        notificacion.Agregar(Result.Success());
        notificacion.Agregar(Result<int>.Failure(ErrorB));

        notificacion.TieneErrores.ShouldBeTrue();
        notificacion.ToFailure().Errors.ShouldBe([ErrorA, ErrorB]);
        notificacion.ToFailure<int>().Errors.ShouldBe([ErrorA, ErrorB]);
    }
}
