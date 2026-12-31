USE MIGASOFT;
GO

CREATE TABLE Articulo
(
	Id INT IDENTITY(1,1) NOT NULL,
    Codigo VARCHAR(10) NOT NULL,
	Descripcion VARCHAR(120) NOT NULL,
    ArticuloTipoId CHAR(1) NOT NULL,
    /* Unidad base: el stock y el kardex del articulo viven siempre en esta unidad. */
    UnidadMedidaId INTEGER NOT NULL,
    ControlaStock BIT NOT NULL,
    AlicuotaIVAId INTEGER NOT NULL,    
    /* G = gravado, E = exento, N = no gravado. Gravado al 0 % no es exento: ARCA los pide por separado. */
    TratamientoIVA CHAR(1) NOT NULL CONSTRAINT DF_Articulo_TratamientoIVA DEFAULT 'G',
    Activo BIT NOT NULL,
	CreateUserId INT NOT NULL,
    CreatedDateUtc DATETIME2(3) NOT NULL CONSTRAINT DF_Articulo_CreatedDate DEFAULT SYSUTCDATETIME(),
    UpdatedUserId INT NULL,
    UpdatedDateUtc DATETIME2(3) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Articulo_IsDeleted DEFAULT 0,
    DeletedUserId INT NULL,
    DeletedDateUtc DATETIME2(3) NULL,
    -- Concurrencia optimista: SQL Server la cambia sola en cada UPDATE de la fila.
    RowVersion ROWVERSION NOT NULL,
    
    CONSTRAINT PK_Articulo PRIMARY KEY (Id),

    CONSTRAINT FK_Articulo_CreateUser
    FOREIGN KEY (CreateUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_Articulo_UpdatedUser
    FOREIGN KEY (UpdatedUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_Articulo_DeletedUser
    FOREIGN KEY (DeletedUserId) REFERENCES Usuario(Id),

    CONSTRAINT FK_Articulo_ArticuloTipo
        FOREIGN KEY (ArticuloTipoId) REFERENCES ArticuloTipo(Id),

    CONSTRAINT FK_Articulo_UnidadMedida
        FOREIGN KEY (UnidadMedidaId) REFERENCES UnidadMedida(Id),

    CONSTRAINT FK_Articulo_AlicuotaIVA
        FOREIGN KEY (AlicuotaIVAId) REFERENCES AlicuotaIVA(Id),

    CONSTRAINT CK_Articulo_TratamientoIVA
        CHECK (TratamientoIVA IN ('G', 'E', 'N'))
)

CREATE UNIQUE INDEX UX_Articulo_Codigo
ON Articulo(Codigo)
WHERE IsDeleted = 0;

CREATE INDEX IX_Articulo_ArticuloTipoId
ON Articulo(ArticuloTipoId);

CREATE INDEX IX_Articulo_UnidadMedidaId
ON Articulo(UnidadMedidaId);

CREATE INDEX IX_Articulo_AlicuotaIVAId
ON Articulo(AlicuotaIVAId);