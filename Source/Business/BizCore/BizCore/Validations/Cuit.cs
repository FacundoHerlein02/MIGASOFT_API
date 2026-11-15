using System;
using System.Collections.Generic;
using System.Text;

namespace BizCore.Validations
{
    public static class Cuit
    {
        private static readonly int[] Pesos = { 5, 4, 3, 2, 7, 6, 5, 4, 3, 2 };

        /// <summary>Quita guiones y espacios de los extremos. No valida.</summary>
        public static string Normalizar(string? cuit)
            => (cuit ?? string.Empty).Replace("-", string.Empty).Trim();

        /// <summary>Valida 11 dígitos y el dígito verificador (módulo 11).</summary>
        public static bool EsValido(string? cuit)
            => CalcularVerificador(cuit) is int dv && dv == VerificadorDeclarado(cuit!);

        /// <summary>Devuelve el verificador esperado, o null si el número es imposible.</summary>
        public static int? CalcularVerificador(string? cuit)
        {
            var digitos = Normalizar(cuit);

            if (digitos.Length != 11)
                return null;

            foreach (var c in digitos)
                if (!char.IsAsciiDigit(c))
                    return null;

            var suma = 0;
            for (var i = 0; i < 10; i++)
                suma += (digitos[i] - '0') * Pesos[i];

            var resto = suma % 11;

            return resto switch
            {
                0 => 0,          // 11 - 0 = 11  →  el dígito es 0
                1 => null,       // 11 - 1 = 10  →  no es un dígito, el CUIT no existe
                _ => 11 - resto
            };
        }

        private static int VerificadorDeclarado(string cuit) => Normalizar(cuit)[10] - '0';
    }
}
