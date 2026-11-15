USE MIGASOFT;
GO

CREATE TABLE AlicuotaIVA
(
	Id INT IDENTITY(1,1) NOT NULL,
    Alicuota DECIMAL(5,2) NOT NULL,  
	CreateUserId INT NOT NULL,
    CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_AlicuotaIVA_CreatedDate DEFAULT SYSUTCDATETIME(),
    UpdatedUserId INT NULL,
    UpdatedDateUtc DATETIME2(3) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_AlicuotaIVA_IsDeleted DEFAULT 0,
    DeletedUserId INT NULL,
    DeletedDateUtc DATETIME2(3) NULL,

    CONSTRAINT PK_AlicuotaIVA PRIMARY KEY (Id),

    CONSTRAINT CK_AlicuotaIVA
        CHECK (Alicuota >= 0 AND Alicuota <= 100)
)
CREATE UNIQUE INDEX UX_AlicuotaIVA_Alicuota
ON AlicuotaIVA(Alicuota)
WHERE IsDeleted = 0;