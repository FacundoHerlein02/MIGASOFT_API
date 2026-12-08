using BizSeguridad.Domain;

namespace BizSeguridad.Interfaces;

/// <summary>Hash lento y con sal de las claves. Nunca se guarda ni se loguea la clave: solo su hash.</summary>
public interface IHasherClaves
{
    string Hashear(string clave);

    ResultadoVerificacionClave Verificar(string hash, string clave);
}
