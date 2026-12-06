USE MIGASOFT;
GO

CREATE TABLE AlicuotaIVA
(
	Id INT IDENTITY(1,1) NOT NULL,
    /* Codigo de alicuota de ARCA (WSFEv1, AlicIva.Id): ARCA identifica la alicuota por codigo, no por porcentaje. */
    CodigoArca INT NOT NULL,
    Descripcion VARCHAR(50) NOT NULL,
    Alicuota DECIMAL(5,2) NOT NULL,
	CreateUserId INT NOT NULL,
    CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_AlicuotaIVA_CreatedDate DEFAULT SYSUTCDATETIME(),
    UpdatedUserId INT NULL,
    UpdatedDateUtc DATETIME2(3) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_AlicuotaIVA_IsDeleted DEFAULT 0,
    DeletedUserId INT NULL,
    DeletedDateUtc DATETIME2(3) NULL,

    CONSTRAINT PK_AlicuotaIVA PRIMARY KEY (Id),

    CONSTRAINT FK_AlicuotaIVA_CreateUser
    FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_AlicuotaIVA_UpdatedUser
    FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_AlicuotaIVA_DeletedUser
    FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

    CONSTRAINT CK_AlicuotaIVA
        CHECK (Alicuota >= 0 AND Alicuota <= 100),

    CONSTRAINT CK_AlicuotaIVA_Descripcion
        CHECK (LEN(LTRIM(RTRIM(Descripcion))) > 0)
)
CREATE UNIQUE INDEX UX_AlicuotaIVA_Alicuota
ON AlicuotaIVA(Alicuota)
WHERE IsDeleted = 0;

CREATE UNIQUE INDEX UX_AlicuotaIVA_CodigoArca
ON AlicuotaIVA(CodigoArca)
WHERE IsDeleted = 0;

/* ----------------------------------------------------------------------------
   SEEDS - codigos verificados en el manual del desarrollador WSFEv1 de ARCA.
   2,5% (9) y 5% (8) existen pero no se pudieron confirmar: la fuente de verdad es
   el metodo FEParamGetTiposIva del web service.
   ---------------------------------------------------------------------------- */
DECLARE @AuditUserId INT = 1;  -- usuario de auditoria del sistema

IF NOT EXISTS (SELECT 1 FROM AlicuotaIVA)
BEGIN
	INSERT INTO AlicuotaIVA (CodigoArca, Descripcion, Alicuota, CreateUserId)
	VALUES
		(3, 'IVA 0%',     0.00, @AuditUserId),
		(4, 'IVA 10,5%', 10.50, @AuditUserId),
		(5, 'IVA 21%',   21.00, @AuditUserId),
		(6, 'IVA 27%',   27.00, @AuditUserId);
END
