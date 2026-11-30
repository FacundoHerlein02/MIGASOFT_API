namespace TestsIntegracion.Infraestructura;

/// <summary>CUIT con dígito verificador correcto, para que el alta de cliente pase la validación.</summary>
internal static class Cuit
{
    private static readonly int[] Pesos = [5, 4, 3, 2, 7, 6, 5, 4, 3, 2];

    /// <summary>Completa los 10 primeros dígitos con su verificador. Si el verificador sería 10 (inválido), prueba el siguiente número.</summary>
    public static string Valido(string diezDigitos)
    {
        var numero = long.Parse(diezDigitos);
        while (true)
        {
            var digitos = numero.ToString("D10");
            var suma = digitos.Select((c, i) => (c - '0') * Pesos[i]).Sum();
            var verificador = (11 - suma % 11) % 11;
            if (verificador != 10)
                return $"{digitos[..2]}-{digitos[2..]}-{verificador}";
            numero++;
        }
    }
}
