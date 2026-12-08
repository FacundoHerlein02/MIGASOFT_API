using ApiWeb.Autenticacion;
using BizSeguridad.Domain;
using BizSeguridad.Interfaces;

namespace TestsIntegracion.Infraestructura;

/// <summary>
/// El hasher real con una pausa opcional: un test la pide para la próxima verificación y, mientras ese request espera
/// (ya leyó al usuario y verificó la clave), mete otra operación en el medio. Así se prueban las carreras del login y
/// del cambio de clave. Sin pausa pedida se comporta igual que el real.
/// </summary>
internal sealed class HasherConPausa : IHasherClaves
{
    // Tope para que un test roto no cuelgue la suite.
    private static readonly TimeSpan EsperaMaxima = TimeSpan.FromSeconds(30);

    private readonly HasherClaves _real = new();
    private Pausa? _pendiente;

    /// <summary>Un request detenido en la verificación: <see cref="LlegoAsync"/> espera a que llegue y <see cref="Seguir"/> lo suelta.</summary>
    public sealed class Pausa
    {
        private readonly SemaphoreSlim _llego = new(0);
        private readonly SemaphoreSlim _seguir = new(0);

        public async Task LlegoAsync(CancellationToken ct)
        {
            if (!await _llego.WaitAsync(EsperaMaxima, ct))
                throw new TimeoutException("Ningún request llegó a verificar una clave.");
        }

        public void Seguir() => _seguir.Release();

        internal void Detener()
        {
            _llego.Release();
            _seguir.Wait(EsperaMaxima);
        }
    }

    public Pausa PausarProximaVerificacion()
    {
        var pausa = new Pausa();
        Volatile.Write(ref _pendiente, pausa);
        return pausa;
    }

    public string Hashear(string clave) => _real.Hashear(clave);

    public ResultadoVerificacionClave Verificar(string hash, string clave)
    {
        var resultado = _real.Verificar(hash, clave);
        Interlocked.Exchange(ref _pendiente, null)?.Detener();
        return resultado;
    }
}
