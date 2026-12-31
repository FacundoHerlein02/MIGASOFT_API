using BizCore.Results;
using BizFacturacion.Commands;
using BizFacturacion.Entities;
using BizFacturacion.Interfaces;
using BizFacturacion.UseCases;
using NSubstitute;

namespace TestsUnidad.Facturacion;

/// <summary>Ramas del ABM de marcas de tarjeta y planes de financiación.</summary>
public class FinanciacionUseCaseTests
{
    private const int Actor = 7;
    private const int Id = 4;
    private const int MarcaId = 9;
    private static readonly byte[] Version = [1, 2, 3];

    private readonly IMarcaTarjetaRepository _marcas = Substitute.For<IMarcaTarjetaRepository>();
    private readonly IPlanFinanciacionRepository _planes = Substitute.For<IPlanFinanciacionRepository>();
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public FinanciacionUseCaseTests()
    {
        var marca = Result<MarcaTarjeta>.Success(new MarcaTarjeta { Id = Id, Descripcion = "Visa" });
        _marcas.GetByIdAsync(Id, Arg.Any<CancellationToken>()).Returns(marca);
        _marcas.AddAsync(Arg.Any<MarcaTarjeta>(), Arg.Any<CancellationToken>()).Returns(marca);
        _marcas.UpdateAsync(Arg.Any<MarcaTarjeta>(), Arg.Any<CancellationToken>()).Returns(marca);
        _marcas.SoftDeleteAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>()).Returns(Result.Success());

        var plan = Result<PlanFinanciacion>.Success(new PlanFinanciacion { Id = Id, Descripcion = "3 cuotas" });
        _planes.GetByIdAsync(Id, Arg.Any<CancellationToken>()).Returns(plan);
        _planes.AddAsync(Arg.Any<PlanFinanciacion>(), Arg.Any<CancellationToken>()).Returns(plan);
        _planes.UpdateAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>()).Returns(plan);
        _planes.SoftDeleteAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<byte[]>(), Arg.Any<CancellationToken>()).Returns(Result.Success());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Una_marca_se_guarda_recortada_solo_si_la_descripcion_esta_libre(bool enUso)
    {
        _marcas.ExisteDescripcionAsync("Visa", null, Arg.Any<CancellationToken>()).Returns(enUso);
        _marcas.ExisteDescripcionAsync("Visa", Id, Arg.Any<CancellationToken>()).Returns(enUso);

        var alta = await new AddMarcaTarjetaUseCase(_marcas).ExecuteAsync(new AltaMarcaTarjetaCommand(Actor, " Visa "), _ct);
        var cambio = await new UpdateMarcaTarjetaUseCase(_marcas)
            .ExecuteAsync(new ModificacionMarcaTarjetaCommand(Actor, Id, " Visa ", false, Version), _ct);

        string[] esperado = enUso ? ["FAC_MARCA_TARJETA_EN_USO"] : [];
        alta.Errors.Select(e => e.Code).ShouldBe(esperado);
        cambio.Errors.Select(e => e.Code).ShouldBe(esperado);
        await _marcas.Received(enUso ? 0 : 1).AddAsync(
            Arg.Is<MarcaTarjeta>(m => m.Descripcion == "Visa" && m.Activo && m.CreateUserId == Actor), Arg.Any<CancellationToken>());
        await _marcas.Received(enUso ? 0 : 1).UpdateAsync(Arg.Is<MarcaTarjeta>(m => m.Id == Id && m.Descripcion == "Visa"
            && !m.Activo && m.UpdatedUserId == Actor && m.RowVersion == Version), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Una_marca_se_da_de_baja_solo_si_no_tiene_planes(bool conPlanes)
    {
        _marcas.TienePlanesAsync(Id, Arg.Any<CancellationToken>()).Returns(conPlanes);

        var resultado = await new DeleteMarcaTarjetaUseCase(_marcas).ExecuteAsync(new BajaMarcaTarjetaCommand(Actor, Id, Version), _ct);

        resultado.Errors.Select(e => e.Code).ShouldBe(conPlanes ? ["FAC_MARCA_TARJETA_CON_PLANES"] : []);
        await _marcas.Received(conPlanes ? 0 : 1).SoftDeleteAsync(Actor, Id, Version, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(null)]
    [InlineData(MarcaId)]
    public async Task Un_plan_nace_activo_mensual_y_recortado(int? marcaId)
    {
        _planes.ExisteMarcaActivaAsync(MarcaId, Arg.Any<CancellationToken>()).Returns(true);

        var resultado = await AltaPlanAsync(marcaId);

        resultado.Errors.ShouldBeEmpty();
        await _planes.Received(1).AddAsync(Arg.Is<PlanFinanciacion>(p => p.Descripcion == "3 cuotas" && p.MarcaTarjetaId == marcaId
            && p.CantidadCuotas == 3 && p.Coeficiente == 1.15m && p.MesesPrimerVencimiento == 1 && p.MesesEntreVencimientos == 1
            && p.Activo && p.CreateUserId == Actor), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task El_alta_de_un_plan_informa_todos_los_errores_juntos()
    {
        _planes.ExisteDescripcionAsync("3 cuotas", null, Arg.Any<CancellationToken>()).Returns(true);
        _planes.ExistePropioConCuotasAsync(3, Arg.Any<CancellationToken>()).Returns(true);

        (await AltaPlanAsync(null)).Errors.Select(e => e.Code).ShouldBe(["FAC_PLAN_DESCRIPCION_EN_USO", "FAC_PLAN_CUOTAS_EN_USO"]);
        // De una tarjeta puede haber varios planes con las mismas cuotas: ahí no se mira el propio.
        (await AltaPlanAsync(MarcaId)).Errors.Select(e => e.Code).ShouldBe(["FAC_REFERENCIA_INEXISTENTE", "FAC_PLAN_DESCRIPCION_EN_USO"]);
        await _planes.DidNotReceive().AddAsync(Arg.Any<PlanFinanciacion>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task De_un_plan_solo_cambian_descripcion_y_estado(bool enUso)
    {
        _planes.ExisteDescripcionAsync("Otro", Id, Arg.Any<CancellationToken>()).Returns(enUso);

        var resultado = await new UpdatePlanFinanciacionUseCase(_planes)
            .ExecuteAsync(new ModificacionPlanFinanciacionCommand(Actor, Id, " Otro ", false, Version), _ct);

        resultado.Errors.Select(e => e.Code).ShouldBe(enUso ? ["FAC_PLAN_DESCRIPCION_EN_USO"] : []);
        await _planes.Received(enUso ? 0 : 1).UpdateAsync(Actor, Id, "Otro", false, Version, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Sin_version_no_se_da_de_baja_ni_una_marca_ni_un_plan()
    {
        var marca = await new DeleteMarcaTarjetaUseCase(_marcas).ExecuteAsync(new BajaMarcaTarjetaCommand(Actor, Id, []), _ct);
        var plan = await new DeletePlanFinanciacionUseCase(_planes).ExecuteAsync(new BajaPlanFinanciacionCommand(Actor, Id, []), _ct);

        marca.Errors.Select(e => e.Code).ShouldBe(["GEN_VERSION_REQUERIDA"]);
        plan.Errors.Select(e => e.Code).ShouldBe(["GEN_VERSION_REQUERIDA"]);
        await _marcas.DidNotReceiveWithAnyArgs().SoftDeleteAsync(default, default, default!, _ct);
        await _planes.DidNotReceiveWithAnyArgs().SoftDeleteAsync(default, default, default!, _ct);
    }

    private Task<Result<PlanFinanciacion>> AltaPlanAsync(int? marcaId) =>
        new AddPlanFinanciacionUseCase(_planes).ExecuteAsync(new AltaPlanFinanciacionCommand(Actor, " 3 cuotas ", marcaId, 3, 1.15m), _ct);
}
