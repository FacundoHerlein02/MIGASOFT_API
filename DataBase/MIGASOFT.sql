/* ============================================================================
   MIGASOFT - Creacion de la base vacia y configuracion
   SQL Server 2025 (17.0)
   ============================================================================ */

USE master;
GO

/* ----------------------------------------------------------------------------
   0) RECREAR DESDE CERO - descomentar SOLO si queres borrar la base actual
   ---------------------------------------------------------------------------- */
-- ALTER DATABASE MIGASOFT SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
-- GO
-- DROP DATABASE MIGASOFT;
-- GO

/* ----------------------------------------------------------------------------
   1) CREACION
   ---------------------------------------------------------------------------- */
IF DB_ID(N'MIGASOFT') IS NULL
BEGIN
    DECLARE @datos NVARCHAR(4000) = CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS NVARCHAR(4000));
    DECLARE @log   NVARCHAR(4000) = CAST(SERVERPROPERTY('InstanceDefaultLogPath')  AS NVARCHAR(4000));

    DECLARE @sql NVARCHAR(MAX) = N'
        CREATE DATABASE MIGASOFT
        ON PRIMARY
        (
            NAME       = N''MIGASOFT'',
            FILENAME   = N''' + @datos + N'MIGASOFT.mdf'',
            SIZE       = 512MB,
            FILEGROWTH = 256MB
        )
        LOG ON
        (
            NAME       = N''MIGASOFT_log'',
            FILENAME   = N''' + @log + N'MIGASOFT_log.ldf'',
            SIZE       = 128MB,
            FILEGROWTH = 256MB
        )
        COLLATE Modern_Spanish_CI_AS;';

    EXEC sp_executesql @sql;
END
GO

/* ----------------------------------------------------------------------------
   2) CONFIGURACION
   ---------------------------------------------------------------------------- */
ALTER DATABASE MIGASOFT SET RECOVERY SIMPLE;
ALTER DATABASE MIGASOFT SET PAGE_VERIFY CHECKSUM;
ALTER DATABASE MIGASOFT SET AUTO_CLOSE OFF;
ALTER DATABASE MIGASOFT SET AUTO_SHRINK OFF;
ALTER DATABASE MIGASOFT SET AUTO_CREATE_STATISTICS ON;
ALTER DATABASE MIGASOFT SET AUTO_UPDATE_STATISTICS ON;
-- 170 = SQL Server 2025. Si produccion es 2022, usar 160.
ALTER DATABASE MIGASOFT SET COMPATIBILITY_LEVEL = 170;
GO

-- Las lecturas no bloquean a las escrituras: un reporte de kardex ya no frena
-- una caja. Consume espacio en tempdb.
ALTER DATABASE MIGASOFT SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE;
GO

-- Query Store: historial de planes y consumo por consulta.
ALTER DATABASE MIGASOFT SET QUERY_STORE = ON
(
    OPERATION_MODE              = READ_WRITE,
    CLEANUP_POLICY              = (STALE_QUERY_THRESHOLD_DAYS = 30),
    DATA_FLUSH_INTERVAL_SECONDS = 900,
    INTERVAL_LENGTH_MINUTES     = 60,
    MAX_STORAGE_SIZE_MB         = 1024,
    QUERY_CAPTURE_MODE          = AUTO,
    SIZE_BASED_CLEANUP_MODE     = AUTO
);
GO

/* ----------------------------------------------------------------------------
   3) VERIFICACION
   ---------------------------------------------------------------------------- */
SELECT name, state_desc, recovery_model_desc, collation_name
FROM sys.databases
WHERE name = N'MIGASOFT';
GO