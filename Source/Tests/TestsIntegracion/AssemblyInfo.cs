using TestsIntegracion.Infraestructura;
using Xunit.Sdk;
using Xunit.v3;

// Una sola API en memoria y una sola base para todo el ensamblado.
[assembly: AssemblyFixture(typeof(ApiFixture))]

// Todos los tests comparten la base MIGASOFT_Tests y la limpian al empezar: corren de a uno.
[assembly: Parallelization(Mode = ParallelMode.None)]
