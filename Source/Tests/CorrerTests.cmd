@echo off
rem ============================================================================
rem  Corre los tests automaticos de la API. Se puede abrir con doble clic.
rem
rem    CorrerTests                 todos los tests
rem    CorrerTests unidad          solo los de unidad        (rapidos, sin base)
rem    CorrerTests arquitectura    solo los de arquitectura  (rapidos, sin base)
rem    CorrerTests integracion     solo los de integracion   (usan MIGASOFT_Tests)
rem    CorrerTests <texto>         solo los tests cuyo nombre contiene <texto>
rem
rem  Guia completa: Documentacion\Tests\README.md
rem ============================================================================
setlocal
rem El script vive en Source\Tests: se para en la raiz del repo (donde esta global.json) para que las rutas sean fijas.
cd /d "%~dp0..\.."

set "SOLUCION=Source\MIGASOFT_API\MIGASOFT_API.slnx"
set "OPCION=%~1"

if "%OPCION%"=="" (
    dotnet test --solution "%SOLUCION%"
) else if /i "%OPCION%"=="unidad" (
    dotnet test --project Source\Tests\TestsUnidad\TestsUnidad.csproj
) else if /i "%OPCION%"=="arquitectura" (
    dotnet test --project Source\Tests\TestsArquitectura\TestsArquitectura.csproj
) else if /i "%OPCION%"=="integracion" (
    dotnet test --project Source\Tests\TestsIntegracion\TestsIntegracion.csproj
) else (
    rem Los proyectos sin ningun test con ese nombre no cuentan como error (codigo de salida 8).
    dotnet test --solution "%SOLUCION%" --filter-method "*%OPCION%*" --ignore-exit-code 8
)
set "RESULTADO=%ERRORLEVEL%"

echo.
if "%RESULTADO%"=="0" (
    echo   TODO OK: los tests pasaron.
) else (
    echo   HAY TESTS EN ROJO: arriba dice cuales fallaron y por que.
    echo   Que hacer: Documentacion\Tests\01_Como_correr_los_tests.md
)
echo.

rem Abierto con doble clic: espera una tecla para que no se cierre la ventana antes de leer el resultado.
echo %CMDCMDLINE% | "%SystemRoot%\System32\find.exe" /i "%~nx0" >nul && pause
exit /b %RESULTADO%
