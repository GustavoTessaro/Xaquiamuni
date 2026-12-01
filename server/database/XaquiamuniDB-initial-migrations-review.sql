IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111054514_InitialIdentitySchema'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111054514_InitialIdentitySchema'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] uniqueidentifier NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111054514_InitialIdentitySchema'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111054514_InitialIdentitySchema'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111054514_InitialIdentitySchema'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111054514_InitialIdentitySchema'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] uniqueidentifier NOT NULL,
        [RoleId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111054514_InitialIdentitySchema'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] uniqueidentifier NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111054514_InitialIdentitySchema'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111054514_InitialIdentitySchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111054514_InitialIdentitySchema'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111054514_InitialIdentitySchema'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111054514_InitialIdentitySchema'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111054514_InitialIdentitySchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]) WHERE [NormalizedEmail] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111054514_InitialIdentitySchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111054514_InitialIdentitySchema'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261111054514_InitialIdentitySchema', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111060917_AddClientePerfilEEnderecos'
)
BEGIN
    CREATE TABLE [ClientePerfis] (
        [UserId] uniqueidentifier NOT NULL,
        [NomeCompleto] nvarchar(150) NOT NULL,
        [CpfCiphertext] nvarchar(16) NOT NULL,
        [CpfNonce] nvarchar(16) NOT NULL,
        [CpfAuthenticationTag] nvarchar(24) NOT NULL,
        [CpfFingerprint] nvarchar(64) NOT NULL,
        [CpfEncryptionKeyVersion] nvarchar(32) NOT NULL,
        [CpfFingerprintKeyVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK_ClientePerfis] PRIMARY KEY ([UserId]),
        CONSTRAINT [FK_ClientePerfis_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111060917_AddClientePerfilEEnderecos'
)
BEGIN
    CREATE TABLE [ClienteEnderecos] (
        [Id] uniqueidentifier NOT NULL,
        [ClienteUserId] uniqueidentifier NOT NULL,
        [Cep] nvarchar(8) NOT NULL,
        [Uf] nvarchar(2) NOT NULL,
        [Cidade] nvarchar(100) NOT NULL,
        [Bairro] nvarchar(100) NOT NULL,
        [Logradouro] nvarchar(150) NOT NULL,
        [Numero] nvarchar(20) NOT NULL,
        [Complemento] nvarchar(100) NULL,
        [IsDefault] bit NOT NULL,
        CONSTRAINT [PK_ClienteEnderecos] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ClienteEnderecos_ClientePerfis_ClienteUserId] FOREIGN KEY ([ClienteUserId]) REFERENCES [ClientePerfis] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111060917_AddClientePerfilEEnderecos'
)
BEGIN
    CREATE INDEX [IX_ClienteEnderecos_ClienteUserId] ON [ClienteEnderecos] ([ClienteUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111060917_AddClientePerfilEEnderecos'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_ClienteEnderecos_DefaultPerClient] ON [ClienteEnderecos] ([ClienteUserId]) WHERE [IsDefault] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111060917_AddClientePerfilEEnderecos'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ClientePerfis_CpfFingerprint] ON [ClientePerfis] ([CpfFingerprint]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111060917_AddClientePerfilEEnderecos'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261111060917_AddClientePerfilEEnderecos', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111221631_AddEmailOutbox'
)
BEGIN
    CREATE TABLE [EmailOutbox] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [MessageType] smallint NOT NULL,
        [Status] smallint NOT NULL,
        [Attempts] int NOT NULL DEFAULT 0,
        [CreatedAtUtc] datetimeoffset(7) NOT NULL,
        [NextAttemptAtUtc] datetimeoffset(7) NOT NULL,
        [CompletedAtUtc] datetimeoffset(7) NULL,
        [ActiveDeduplicationKey] nvarchar(128) NULL,
        [LeaseExpiresAtUtc] datetimeoffset(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_EmailOutbox] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_EmailOutbox_Attempts_NonNegative] CHECK ([Attempts] >= 0),
        CONSTRAINT [CK_EmailOutbox_MessageType_Valid] CHECK ([MessageType] IN (1)),
        CONSTRAINT [CK_EmailOutbox_Status_Valid] CHECK ([Status] IN (1, 2, 3, 4, 5)),
        CONSTRAINT [CK_EmailOutbox_Timestamps_Utc] CHECK (DATEPART(TZOFFSET, [CreatedAtUtc]) = 0 AND DATEPART(TZOFFSET, [NextAttemptAtUtc]) = 0 AND ([CompletedAtUtc] IS NULL OR DATEPART(TZOFFSET, [CompletedAtUtc]) = 0) AND ([LeaseExpiresAtUtc] IS NULL OR DATEPART(TZOFFSET, [LeaseExpiresAtUtc]) = 0)),
        CONSTRAINT [FK_EmailOutbox_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111221631_AddEmailOutbox'
)
BEGIN
    CREATE INDEX [IX_EmailOutbox_Queue] ON [EmailOutbox] ([Status], [NextAttemptAtUtc], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111221631_AddEmailOutbox'
)
BEGIN
    CREATE INDEX [IX_EmailOutbox_UserId] ON [EmailOutbox] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111221631_AddEmailOutbox'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_EmailOutbox_ActiveDeduplicationKey] ON [EmailOutbox] ([ActiveDeduplicationKey]) WHERE [ActiveDeduplicationKey] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261111221631_AddEmailOutbox'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261111221631_AddEmailOutbox', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112023420_AddPasswordResetEmailOutboxType'
)
BEGIN
    ALTER TABLE [EmailOutbox] DROP CONSTRAINT [CK_EmailOutbox_MessageType_Valid];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112023420_AddPasswordResetEmailOutboxType'
)
BEGIN
    EXEC(N'ALTER TABLE [EmailOutbox] ADD CONSTRAINT [CK_EmailOutbox_MessageType_Valid] CHECK ([MessageType] IN (1, 2))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112023420_AddPasswordResetEmailOutboxType'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261112023420_AddPasswordResetEmailOutboxType', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112033043_AddPasswordResetCredentialGenerationFingerprint'
)
BEGIN
    ALTER TABLE [EmailOutbox] ADD [CredentialGenerationFingerprint] binary(32) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112033043_AddPasswordResetCredentialGenerationFingerprint'
)
BEGIN
    EXEC(N'ALTER TABLE [EmailOutbox] ADD CONSTRAINT [CK_EmailOutbox_CredentialGenerationFingerprint_Valid] CHECK (([MessageType] = 1 AND [CredentialGenerationFingerprint] IS NULL) OR ([MessageType] = 2 AND [CredentialGenerationFingerprint] IS NOT NULL))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261112033043_AddPasswordResetCredentialGenerationFingerprint'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261112033043_AddPasswordResetCredentialGenerationFingerprint', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115000009_AddCategorias'
)
BEGIN
    CREATE TABLE [Categorias] (
        [Id] uniqueidentifier NOT NULL,
        [Nome] nvarchar(100) NOT NULL,
        [NomeNormalizado] nvarchar(100) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [Descricao] nvarchar(500) NULL,
        [Ativa] bit NOT NULL,
        [OrdemExibicao] int NOT NULL,
        CONSTRAINT [PK_Categorias] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Categorias_OrdemExibicao_NonNegative] CHECK ([OrdemExibicao] >= 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115000009_AddCategorias'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Categorias_NomeNormalizado] ON [Categorias] ([NomeNormalizado]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115000009_AddCategorias'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261115000009_AddCategorias', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115021210_AddProdutosEVariantes'
)
BEGIN
    CREATE TABLE [Produtos] (
        [Id] uniqueidentifier NOT NULL,
        [Nome] nvarchar(200) NOT NULL,
        [Descricao] nvarchar(4000) NULL,
        [CategoriaId] uniqueidentifier NOT NULL,
        [Publicado] bit NOT NULL,
        CONSTRAINT [PK_Produtos] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Produtos_Nome_NotBlank] CHECK (LEN(LTRIM(RTRIM([Nome]))) > 0),
        CONSTRAINT [FK_Produtos_Categorias_CategoriaId] FOREIGN KEY ([CategoriaId]) REFERENCES [Categorias] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115021210_AddProdutosEVariantes'
)
BEGIN
    CREATE TABLE [ProdutoVariantes] (
        [Id] uniqueidentifier NOT NULL,
        [ProdutoId] uniqueidentifier NOT NULL,
        [Identificacao] nvarchar(100) NOT NULL,
        [IdentificacaoNormalizada] nvarchar(100) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [UnidadeVenda] nvarchar(10) NOT NULL,
        [PrecoVenda] decimal(18,2) NOT NULL,
        [Ativa] bit NOT NULL,
        [Padrao] bit NOT NULL,
        CONSTRAINT [PK_ProdutoVariantes] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ProdutoVariantes_Default_Active] CHECK ([Padrao] = 0 OR [Ativa] = 1),
        CONSTRAINT [CK_ProdutoVariantes_Identificacao_NotBlank] CHECK (LEN(LTRIM(RTRIM([Identificacao]))) > 0),
        CONSTRAINT [CK_ProdutoVariantes_PrecoVenda_Positive] CHECK ([PrecoVenda] > 0),
        CONSTRAINT [CK_ProdutoVariantes_UnidadeVenda_NotBlank] CHECK (LEN(LTRIM(RTRIM([UnidadeVenda]))) > 0),
        CONSTRAINT [FK_ProdutoVariantes_Produtos_ProdutoId] FOREIGN KEY ([ProdutoId]) REFERENCES [Produtos] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115021210_AddProdutosEVariantes'
)
BEGIN
    CREATE INDEX [IX_Produtos_CategoriaId] ON [Produtos] ([CategoriaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115021210_AddProdutosEVariantes'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_ProdutoVariantes_DefaultPerProduto] ON [ProdutoVariantes] ([ProdutoId]) WHERE [Padrao] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115021210_AddProdutosEVariantes'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ProdutoVariantes_ProdutoId_IdentificacaoNormalizada] ON [ProdutoVariantes] ([ProdutoId], [IdentificacaoNormalizada]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115021210_AddProdutosEVariantes'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261115021210_AddProdutosEVariantes', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115035906_AddProdutoCaracteristicasEMedidasFisicas'
)
BEGIN
    ALTER TABLE [ProdutoVariantes] ADD [CombinacaoHash] binary(32) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115035906_AddProdutoCaracteristicasEMedidasFisicas'
)
BEGIN
    ALTER TABLE [ProdutoVariantes] ADD [PesoLiquidoGramas] decimal(12,3) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115035906_AddProdutoCaracteristicasEMedidasFisicas'
)
BEGIN
    ALTER TABLE [ProdutoVariantes] ADD [VolumeLiquidoMililitros] decimal(12,3) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115035906_AddProdutoCaracteristicasEMedidasFisicas'
)
BEGIN
    ALTER TABLE [ProdutoVariantes] ADD CONSTRAINT [AK_ProdutoVariantes_ProdutoId_Id] UNIQUE ([ProdutoId], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115035906_AddProdutoCaracteristicasEMedidasFisicas'
)
BEGIN
    CREATE TABLE [ProdutoCaracteristicas] (
        [Id] uniqueidentifier NOT NULL,
        [ProdutoId] uniqueidentifier NOT NULL,
        [Nome] nvarchar(100) NOT NULL,
        [NomeNormalizado] nvarchar(100) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [TipoMedidaFisica] smallint NULL,
        CONSTRAINT [PK_ProdutoCaracteristicas] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProdutoCaracteristicas_ProdutoId_Id] UNIQUE ([ProdutoId], [Id]),
        CONSTRAINT [CK_ProdutoCaracteristicas_Nome_NotBlank] CHECK (LEN(LTRIM(RTRIM([Nome]))) > 0),
        CONSTRAINT [CK_ProdutoCaracteristicas_TipoMedidaFisica_Valid] CHECK ([TipoMedidaFisica] IS NULL OR [TipoMedidaFisica] IN (1, 2)),
        CONSTRAINT [FK_ProdutoCaracteristicas_Produtos_ProdutoId] FOREIGN KEY ([ProdutoId]) REFERENCES [Produtos] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115035906_AddProdutoCaracteristicasEMedidasFisicas'
)
BEGIN
    CREATE TABLE [ProdutoCaracteristicaValores] (
        [Id] uniqueidentifier NOT NULL,
        [ProdutoId] uniqueidentifier NOT NULL,
        [ProdutoCaracteristicaId] uniqueidentifier NOT NULL,
        [Nome] nvarchar(100) NOT NULL,
        [NomeNormalizado] nvarchar(100) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [ValorMedidaCanonico] decimal(12,3) NULL,
        CONSTRAINT [PK_ProdutoCaracteristicaValores] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProdutoCaracteristicaValores_Produto_Caracteristica_Id] UNIQUE ([ProdutoId], [ProdutoCaracteristicaId], [Id]),
        CONSTRAINT [CK_ProdutoCaracteristicaValores_ValorMedidaCanonico_Positive] CHECK ([ValorMedidaCanonico] IS NULL OR [ValorMedidaCanonico] > 0),
        CONSTRAINT [FK_ProdutoCaracteristicaValores_ProdutoCaracteristicas_ProdutoId_ProdutoCaracteristicaId] FOREIGN KEY ([ProdutoId], [ProdutoCaracteristicaId]) REFERENCES [ProdutoCaracteristicas] ([ProdutoId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115035906_AddProdutoCaracteristicasEMedidasFisicas'
)
BEGIN
    CREATE TABLE [ProdutoVarianteCaracteristicaValores] (
        [ProdutoVarianteId] uniqueidentifier NOT NULL,
        [ProdutoCaracteristicaId] uniqueidentifier NOT NULL,
        [ProdutoId] uniqueidentifier NOT NULL,
        [ProdutoCaracteristicaValorId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ProdutoVarianteCaracteristicaValores] PRIMARY KEY ([ProdutoVarianteId], [ProdutoCaracteristicaId]),
        CONSTRAINT [FK_ProdutoVarianteCaracteristicaValores_ProdutoCaracteristicaValores_ProdutoId_ProdutoCaracteristicaId_ProdutoCaracteristicaVal~] FOREIGN KEY ([ProdutoId], [ProdutoCaracteristicaId], [ProdutoCaracteristicaValorId]) REFERENCES [ProdutoCaracteristicaValores] ([ProdutoId], [ProdutoCaracteristicaId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProdutoVarianteCaracteristicaValores_ProdutoCaracteristicas_ProdutoId_ProdutoCaracteristicaId] FOREIGN KEY ([ProdutoId], [ProdutoCaracteristicaId]) REFERENCES [ProdutoCaracteristicas] ([ProdutoId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProdutoVarianteCaracteristicaValores_ProdutoVariantes_ProdutoId_ProdutoVarianteId] FOREIGN KEY ([ProdutoId], [ProdutoVarianteId]) REFERENCES [ProdutoVariantes] ([ProdutoId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115035906_AddProdutoCaracteristicasEMedidasFisicas'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_ProdutoVariantes_ProdutoId_CombinacaoHash] ON [ProdutoVariantes] ([ProdutoId], [CombinacaoHash]) WHERE [CombinacaoHash] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115035906_AddProdutoCaracteristicasEMedidasFisicas'
)
BEGIN
    EXEC(N'ALTER TABLE [ProdutoVariantes] ADD CONSTRAINT [CK_ProdutoVariantes_PesoLiquidoGramas_Positive] CHECK ([PesoLiquidoGramas] IS NULL OR [PesoLiquidoGramas] > 0)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115035906_AddProdutoCaracteristicasEMedidasFisicas'
)
BEGIN
    EXEC(N'ALTER TABLE [ProdutoVariantes] ADD CONSTRAINT [CK_ProdutoVariantes_VolumeLiquidoMililitros_Positive] CHECK ([VolumeLiquidoMililitros] IS NULL OR [VolumeLiquidoMililitros] > 0)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115035906_AddProdutoCaracteristicasEMedidasFisicas'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ProdutoCaracteristicas_ProdutoId_NomeNormalizado] ON [ProdutoCaracteristicas] ([ProdutoId], [NomeNormalizado]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115035906_AddProdutoCaracteristicasEMedidasFisicas'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_ProdutoCaracteristicas_ProdutoId_TipoMedidaFisica] ON [ProdutoCaracteristicas] ([ProdutoId], [TipoMedidaFisica]) WHERE [TipoMedidaFisica] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115035906_AddProdutoCaracteristicasEMedidasFisicas'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ProdutoCaracteristicaValores_Produto_Caracteristica_NomeNormalizado] ON [ProdutoCaracteristicaValores] ([ProdutoId], [ProdutoCaracteristicaId], [NomeNormalizado]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115035906_AddProdutoCaracteristicasEMedidasFisicas'
)
BEGIN
    CREATE INDEX [IX_ProdutoVarianteCaracteristicaValores_Produto_Variante] ON [ProdutoVarianteCaracteristicaValores] ([ProdutoId], [ProdutoVarianteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115035906_AddProdutoCaracteristicasEMedidasFisicas'
)
BEGIN
    CREATE INDEX [IX_ProdutoVarianteCaracteristicaValores_ProdutoId_ProdutoCaracteristicaId_ProdutoCaracteristicaValorId] ON [ProdutoVarianteCaracteristicaValores] ([ProdutoId], [ProdutoCaracteristicaId], [ProdutoCaracteristicaValorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115035906_AddProdutoCaracteristicasEMedidasFisicas'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261115035906_AddProdutoCaracteristicasEMedidasFisicas', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115184700_AddProdutoImagens'
)
BEGIN
    CREATE TABLE [ProdutoImagens] (
        [Id] uniqueidentifier NOT NULL,
        [ProdutoId] uniqueidentifier NOT NULL,
        [ChaveArmazenamento] nvarchar(512) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [NomeOriginal] nvarchar(255) NOT NULL,
        [TipoConteudo] nvarchar(100) NOT NULL,
        [TamanhoBytes] bigint NOT NULL,
        [LarguraPixels] int NOT NULL,
        [AlturaPixels] int NOT NULL,
        [OrdemExibicao] int NOT NULL,
        [SlotGaleria] int NOT NULL,
        [Principal] bit NOT NULL,
        [CriadoEmUtc] datetimeoffset(7) NOT NULL,
        CONSTRAINT [PK_ProdutoImagens] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProdutoImagens_ProdutoId_Id] UNIQUE ([ProdutoId], [Id]),
        CONSTRAINT [CK_ProdutoImagens_CriadoEmUtc] CHECK (DATEPART(TZOFFSET, [CriadoEmUtc]) = 0),
        CONSTRAINT [CK_ProdutoImagens_Dimensoes_Positive] CHECK ([LarguraPixels] > 0 AND [AlturaPixels] > 0),
        CONSTRAINT [CK_ProdutoImagens_Metadata_NotBlank] CHECK (LEN(LTRIM(RTRIM([ChaveArmazenamento]))) > 0 AND LEN(LTRIM(RTRIM([NomeOriginal]))) > 0 AND LEN(LTRIM(RTRIM([TipoConteudo]))) > 0),
        CONSTRAINT [CK_ProdutoImagens_OrdemExibicao_Valid] CHECK ([OrdemExibicao] BETWEEN 1 AND 5),
        CONSTRAINT [CK_ProdutoImagens_SlotGaleria_Valid] CHECK ([SlotGaleria] BETWEEN 1 AND 5),
        CONSTRAINT [CK_ProdutoImagens_TamanhoBytes_Positive] CHECK ([TamanhoBytes] > 0),
        CONSTRAINT [FK_ProdutoImagens_Produtos_ProdutoId] FOREIGN KEY ([ProdutoId]) REFERENCES [Produtos] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115184700_AddProdutoImagens'
)
BEGIN
    CREATE TABLE [ProdutoImagemVariantes] (
        [ProdutoImagemId] uniqueidentifier NOT NULL,
        [ProdutoVarianteId] uniqueidentifier NOT NULL,
        [ProdutoId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ProdutoImagemVariantes] PRIMARY KEY ([ProdutoImagemId], [ProdutoVarianteId]),
        CONSTRAINT [FK_ProdutoImagemVariantes_ProdutoImagens_ProdutoId_ProdutoImagemId] FOREIGN KEY ([ProdutoId], [ProdutoImagemId]) REFERENCES [ProdutoImagens] ([ProdutoId], [Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ProdutoImagemVariantes_ProdutoVariantes_ProdutoId_ProdutoVarianteId] FOREIGN KEY ([ProdutoId], [ProdutoVarianteId]) REFERENCES [ProdutoVariantes] ([ProdutoId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115184700_AddProdutoImagens'
)
BEGIN
    CREATE INDEX [IX_ProdutoImagemVariantes_Produto_Variante] ON [ProdutoImagemVariantes] ([ProdutoId], [ProdutoVarianteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115184700_AddProdutoImagens'
)
BEGIN
    CREATE INDEX [IX_ProdutoImagemVariantes_ProdutoId_ProdutoImagemId] ON [ProdutoImagemVariantes] ([ProdutoId], [ProdutoImagemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115184700_AddProdutoImagens'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ProdutoImagens_ChaveArmazenamento] ON [ProdutoImagens] ([ChaveArmazenamento]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115184700_AddProdutoImagens'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_ProdutoImagens_PrincipalPorProduto] ON [ProdutoImagens] ([ProdutoId]) WHERE [Principal] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115184700_AddProdutoImagens'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ProdutoImagens_ProdutoId_SlotGaleria] ON [ProdutoImagens] ([ProdutoId], [SlotGaleria]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115184700_AddProdutoImagens'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261115184700_AddProdutoImagens', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116165809_PersistirInsumosEFormasCompra'
)
BEGIN
    CREATE TABLE [InsumosEstoque] (
        [Id] uniqueidentifier NOT NULL,
        [Nome] nvarchar(200) NOT NULL,
        [NomeNormalizado] nvarchar(200) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [Tipo] smallint NOT NULL,
        [UnidadeBase] smallint NOT NULL,
        [EstoqueMinimo_ValorBase] decimal(18,6) NULL,
        [EstoqueMinimo_UnidadeBase] smallint NULL,
        [EstoqueMinimo_Dimensao] smallint NULL,
        [ControlaLote] bit NOT NULL,
        [ValidadeObrigatoria] bit NOT NULL,
        [Ativo] bit NOT NULL,
        [Versao] rowversion NOT NULL,
        CONSTRAINT [PK_InsumosEstoque] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_InsumosEstoque_EstoqueMinimo_Valid] CHECK (([EstoqueMinimo_ValorBase] IS NULL AND [EstoqueMinimo_UnidadeBase] IS NULL AND [EstoqueMinimo_Dimensao] IS NULL) OR ([EstoqueMinimo_ValorBase] IS NOT NULL AND [EstoqueMinimo_UnidadeBase] IS NOT NULL AND [EstoqueMinimo_Dimensao] IS NOT NULL AND [EstoqueMinimo_UnidadeBase] = [UnidadeBase] AND ([EstoqueMinimo_UnidadeBase] = 1 AND [EstoqueMinimo_Dimensao] = 1 OR [EstoqueMinimo_UnidadeBase] = 3 AND [EstoqueMinimo_Dimensao] = 2 OR [EstoqueMinimo_UnidadeBase] = 5 AND [EstoqueMinimo_Dimensao] = 3) AND [EstoqueMinimo_ValorBase] >= 0 AND ([UnidadeBase] <> 5 OR [EstoqueMinimo_ValorBase] = FLOOR([EstoqueMinimo_ValorBase])))),
        CONSTRAINT [CK_InsumosEstoque_Nome_NotBlank] CHECK (LEN(LTRIM(RTRIM([Nome]))) > 0 AND LEN(LTRIM(RTRIM([NomeNormalizado]))) > 0),
        CONSTRAINT [CK_InsumosEstoque_Tipo_Valid] CHECK ([Tipo] IN (1, 2, 3)),
        CONSTRAINT [CK_InsumosEstoque_UnidadeBase_Valid] CHECK ([UnidadeBase] IN (1, 3, 5)),
        CONSTRAINT [CK_InsumosEstoque_ValidadeRequerLote] CHECK ([ValidadeObrigatoria] = 0 OR [ControlaLote] = 1)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116165809_PersistirInsumosEFormasCompra'
)
BEGIN
    CREATE TABLE [FormasCompraInsumo] (
        [Id] uniqueidentifier NOT NULL,
        [InsumoId] uniqueidentifier NOT NULL,
        [Nome] nvarchar(100) NOT NULL,
        [NomeNormalizado] nvarchar(100) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [Fator_ValorBase] decimal(18,6) NOT NULL,
        [Fator_UnidadeBase] smallint NOT NULL,
        [Fator_Dimensao] smallint NOT NULL,
        [Ativa] bit NOT NULL,
        [Versao] rowversion NOT NULL,
        CONSTRAINT [PK_FormasCompraInsumo] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_FormasCompraInsumo_Fator_Valid] CHECK ([Fator_ValorBase] > 0 AND ([Fator_UnidadeBase] = 1 AND [Fator_Dimensao] = 1 OR [Fator_UnidadeBase] = 3 AND [Fator_Dimensao] = 2 OR [Fator_UnidadeBase] = 5 AND [Fator_Dimensao] = 3) AND ([Fator_UnidadeBase] <> 5 OR [Fator_ValorBase] = FLOOR([Fator_ValorBase]))),
        CONSTRAINT [CK_FormasCompraInsumo_Nome_NotBlank] CHECK (LEN(LTRIM(RTRIM([Nome]))) > 0 AND LEN(LTRIM(RTRIM([NomeNormalizado]))) > 0),
        CONSTRAINT [FK_FormasCompraInsumo_InsumosEstoque_InsumoId] FOREIGN KEY ([InsumoId]) REFERENCES [InsumosEstoque] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116165809_PersistirInsumosEFormasCompra'
)
BEGIN
    CREATE UNIQUE INDEX [UX_FormasCompraInsumo_InsumoId_NomeNormalizado] ON [FormasCompraInsumo] ([InsumoId], [NomeNormalizado]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116165809_PersistirInsumosEFormasCompra'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261116165809_PersistirInsumosEFormasCompra', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116171157_PersistirLotesESaldosInsumo'
)
BEGIN
    CREATE TABLE [LotesInsumo] (
        [Id] uniqueidentifier NOT NULL,
        [InsumoId] uniqueidentifier NOT NULL,
        [Identificacao] nvarchar(100) NOT NULL,
        [DataEntrada] date NOT NULL,
        [DataValidade] date NULL,
        [Fornecedor] nvarchar(200) NULL,
        [Bloqueado] bit NOT NULL,
        [Versao] rowversion NOT NULL,
        CONSTRAINT [PK_LotesInsumo] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_LotesInsumo_InsumoId_Id] UNIQUE ([InsumoId], [Id]),
        CONSTRAINT [CK_LotesInsumo_Fornecedor_NotBlank] CHECK ([Fornecedor] IS NULL OR LEN(LTRIM(RTRIM([Fornecedor]))) > 0),
        CONSTRAINT [CK_LotesInsumo_Identificacao_NotBlank] CHECK (LEN(LTRIM(RTRIM([Identificacao]))) > 0),
        CONSTRAINT [FK_LotesInsumo_InsumosEstoque_InsumoId] FOREIGN KEY ([InsumoId]) REFERENCES [InsumosEstoque] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116171157_PersistirLotesESaldosInsumo'
)
BEGIN
    CREATE TABLE [SaldosInsumo] (
        [Id] uniqueidentifier NOT NULL,
        [InsumoId] uniqueidentifier NOT NULL,
        [LoteId] uniqueidentifier NULL,
        [Quantidade_ValorBase] decimal(18,6) NOT NULL,
        [Quantidade_UnidadeBase] smallint NOT NULL,
        [Quantidade_Dimensao] smallint NOT NULL,
        [Versao] rowversion NOT NULL,
        CONSTRAINT [PK_SaldosInsumo] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_SaldosInsumo_Quantidade_Valid] CHECK ([Quantidade_ValorBase] >= 0 AND ([Quantidade_UnidadeBase] = 1 AND [Quantidade_Dimensao] = 1 OR [Quantidade_UnidadeBase] = 3 AND [Quantidade_Dimensao] = 2 OR [Quantidade_UnidadeBase] = 5 AND [Quantidade_Dimensao] = 3) AND ([Quantidade_UnidadeBase] <> 5 OR [Quantidade_ValorBase] = FLOOR([Quantidade_ValorBase]))),
        CONSTRAINT [FK_SaldosInsumo_InsumosEstoque_InsumoId] FOREIGN KEY ([InsumoId]) REFERENCES [InsumosEstoque] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SaldosInsumo_LotesInsumo_InsumoId_LoteId] FOREIGN KEY ([InsumoId], [LoteId]) REFERENCES [LotesInsumo] ([InsumoId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116171157_PersistirLotesESaldosInsumo'
)
BEGIN
    CREATE INDEX [IX_LotesInsumo_InsumoId_DataValidade] ON [LotesInsumo] ([InsumoId], [DataValidade]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116171157_PersistirLotesESaldosInsumo'
)
BEGIN
    CREATE INDEX [IX_LotesInsumo_InsumoId_Identificacao] ON [LotesInsumo] ([InsumoId], [Identificacao]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116171157_PersistirLotesESaldosInsumo'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_SaldosInsumo_InsumoId_Agregado] ON [SaldosInsumo] ([InsumoId]) WHERE [LoteId] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116171157_PersistirLotesESaldosInsumo'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_SaldosInsumo_InsumoId_LoteId] ON [SaldosInsumo] ([InsumoId], [LoteId]) WHERE [LoteId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116171157_PersistirLotesESaldosInsumo'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261116171157_PersistirLotesESaldosInsumo', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173714_RegistrarEntradasInsumos'
)
BEGIN
    CREATE TABLE [MovimentosInsumo] (
        [Id] uniqueidentifier NOT NULL,
        [InsumoId] uniqueidentifier NOT NULL,
        [LoteId] uniqueidentifier NULL,
        [ResponsavelId] uniqueidentifier NOT NULL,
        [Tipo] smallint NOT NULL,
        [QuantidadeOriginal] decimal(18,6) NOT NULL,
        [UnidadeOriginal] smallint NULL,
        [FormaCompraId] uniqueidentifier NULL,
        [FormaCompraNome] nvarchar(100) NULL,
        [FatorCompra_ValorBase] decimal(18,6) NULL,
        [FatorCompra_UnidadeBase] smallint NULL,
        [FatorCompra_Dimensao] smallint NULL,
        [QuantidadeBase_ValorBase] decimal(18,6) NOT NULL,
        [QuantidadeBase_UnidadeBase] smallint NOT NULL,
        [QuantidadeBase_Dimensao] smallint NOT NULL,
        [SaldoAnterior_ValorBase] decimal(18,6) NOT NULL,
        [SaldoAnterior_UnidadeBase] smallint NOT NULL,
        [SaldoAnterior_Dimensao] smallint NOT NULL,
        [SaldoPosterior_ValorBase] decimal(18,6) NOT NULL,
        [SaldoPosterior_UnidadeBase] smallint NOT NULL,
        [SaldoPosterior_Dimensao] smallint NOT NULL,
        [CustoTotal] decimal(18,2) NULL,
        [CustoPorUnidadeBase] decimal(38,14) NULL,
        [Motivo] nvarchar(120) NOT NULL,
        [Observacao] nvarchar(500) NULL,
        [RegistradoEmUtc] datetimeoffset(7) NOT NULL,
        [ChaveIdempotencia] nvarchar(128) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [FingerprintRequisicao] binary(32) NOT NULL,
        CONSTRAINT [PK_MovimentosInsumo] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_MovimentosInsumo_Custo_Valid] CHECK (([CustoTotal] IS NULL AND [CustoPorUnidadeBase] IS NULL) OR ([CustoTotal] IS NOT NULL AND [CustoPorUnidadeBase] IS NOT NULL AND [CustoTotal] >= 0 AND [CustoPorUnidadeBase] >= 0)),
        CONSTRAINT [CK_MovimentosInsumo_Entrada_Valid] CHECK ([QuantidadeOriginal] > 0 AND [QuantidadeBase_ValorBase] > 0 AND [SaldoAnterior_ValorBase] >= 0 AND [SaldoPosterior_ValorBase] = [SaldoAnterior_ValorBase] + [QuantidadeBase_ValorBase] AND [SaldoAnterior_UnidadeBase] = [QuantidadeBase_UnidadeBase] AND [SaldoPosterior_UnidadeBase] = [QuantidadeBase_UnidadeBase] AND [SaldoAnterior_Dimensao] = [QuantidadeBase_Dimensao] AND [SaldoPosterior_Dimensao] = [QuantidadeBase_Dimensao]),
        CONSTRAINT [CK_MovimentosInsumo_Origem_Valid] CHECK ((([FormaCompraId] IS NULL AND [FormaCompraNome] IS NULL AND [FatorCompra_ValorBase] IS NULL AND [FatorCompra_UnidadeBase] IS NULL AND [FatorCompra_Dimensao] IS NULL AND [UnidadeOriginal] IS NOT NULL AND [QuantidadeOriginal] > 0) OR ([FormaCompraId] IS NOT NULL AND [FormaCompraNome] IS NOT NULL AND LEN(LTRIM(RTRIM([FormaCompraNome]))) > 0 AND [FatorCompra_ValorBase] > 0 AND [FatorCompra_UnidadeBase] IS NOT NULL AND [FatorCompra_Dimensao] IS NOT NULL AND [UnidadeOriginal] IS NULL AND [QuantidadeOriginal] = FLOOR([QuantidadeOriginal]) AND [FatorCompra_Dimensao] = [QuantidadeBase_Dimensao] AND (([FatorCompra_UnidadeBase] = 1 AND [FatorCompra_Dimensao] = 1) OR ([FatorCompra_UnidadeBase] = 3 AND [FatorCompra_Dimensao] = 2) OR ([FatorCompra_UnidadeBase] = 5 AND [FatorCompra_Dimensao] = 3)))) AND (([UnidadeOriginal] IS NULL) OR ([UnidadeOriginal] = 1 AND [QuantidadeBase_UnidadeBase] = 1) OR ([UnidadeOriginal] = 2 AND [QuantidadeBase_UnidadeBase] = 1 OR [UnidadeOriginal] IN (3, 4) AND [QuantidadeBase_UnidadeBase] = 3 OR [UnidadeOriginal] = 5 AND [QuantidadeBase_UnidadeBase] = 5))),
        CONSTRAINT [CK_MovimentosInsumo_Responsavel_NotEmpty] CHECK ([ResponsavelId] <> '00000000-0000-0000-0000-000000000000'),
        CONSTRAINT [CK_MovimentosInsumo_Timestamps_Utc] CHECK (DATEPART(TZOFFSET, [RegistradoEmUtc]) = 0),
        CONSTRAINT [CK_MovimentosInsumo_Tipo_Valid] CHECK ([Tipo] IN (1, 2)),
        CONSTRAINT [FK_MovimentosInsumo_InsumosEstoque_InsumoId] FOREIGN KEY ([InsumoId]) REFERENCES [InsumosEstoque] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MovimentosInsumo_LotesInsumo_InsumoId_LoteId] FOREIGN KEY ([InsumoId], [LoteId]) REFERENCES [LotesInsumo] ([InsumoId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173714_RegistrarEntradasInsumos'
)
BEGIN
    CREATE INDEX [IX_MovimentosInsumo_InsumoId_LoteId_RegistradoEmUtc] ON [MovimentosInsumo] ([InsumoId], [LoteId], [RegistradoEmUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173714_RegistrarEntradasInsumos'
)
BEGIN
    CREATE UNIQUE INDEX [UX_MovimentosInsumo_ResponsavelId_ChaveIdempotencia] ON [MovimentosInsumo] ([ResponsavelId], [ChaveIdempotencia]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173714_RegistrarEntradasInsumos'
)
BEGIN
    EXEC(N'
    CREATE TRIGGER [dbo].[TR_MovimentosInsumo_AppendOnly]
    ON [dbo].[MovimentosInsumo]
    AFTER UPDATE, DELETE
    AS
    BEGIN
        SET NOCOUNT ON;
        THROW 51002, ''Movimentos de insumo são append-only.'', 1;
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116173714_RegistrarEntradasInsumos'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261116173714_RegistrarEntradasInsumos', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    ALTER TABLE [MovimentosInsumo] DROP CONSTRAINT [CK_MovimentosInsumo_Custo_Valid];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    ALTER TABLE [MovimentosInsumo] DROP CONSTRAINT [CK_MovimentosInsumo_Entrada_Valid];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    ALTER TABLE [MovimentosInsumo] DROP CONSTRAINT [CK_MovimentosInsumo_Origem_Valid];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    ALTER TABLE [MovimentosInsumo] DROP CONSTRAINT [CK_MovimentosInsumo_Tipo_Valid];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    ALTER TABLE [MovimentosInsumo] ADD [Direcao] smallint NOT NULL DEFAULT CAST(1 AS smallint);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    ALTER TABLE [MovimentosInsumo] ADD [MovimentoOriginalId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    ALTER TABLE [MovimentosInsumo] ADD [QuantidadeContada_Dimensao] smallint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    ALTER TABLE [MovimentosInsumo] ADD [QuantidadeContada_UnidadeBase] smallint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    ALTER TABLE [MovimentosInsumo] ADD [QuantidadeContada_ValorBase] decimal(18,6) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    CREATE TABLE [AjustesSemDiferencaInsumo] (
        [ResponsavelId] uniqueidentifier NOT NULL,
        [ChaveIdempotencia] nvarchar(128) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [FingerprintRequisicao] binary(32) NOT NULL,
        [RegistradoEmUtc] datetimeoffset(7) NOT NULL,
        CONSTRAINT [PK_AjustesSemDiferencaInsumo] PRIMARY KEY ([ResponsavelId], [ChaveIdempotencia]),
        CONSTRAINT [CK_AjustesSemDiferencaInsumo_Chave_NotBlank] CHECK (LEN(LTRIM(RTRIM([ChaveIdempotencia]))) > 0),
        CONSTRAINT [CK_AjustesSemDiferencaInsumo_Responsavel_NotEmpty] CHECK ([ResponsavelId] <> '00000000-0000-0000-0000-000000000000'),
        CONSTRAINT [CK_AjustesSemDiferencaInsumo_Timestamp_Utc] CHECK (DATEPART(TZOFFSET, [RegistradoEmUtc]) = 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    EXEC(N'
    CREATE TRIGGER [dbo].[TR_AjustesSemDiferencaInsumo_AppendOnly]
    ON [dbo].[AjustesSemDiferencaInsumo]
    AFTER UPDATE, DELETE
    AS
    BEGIN
        SET NOCOUNT ON;
        THROW 51005, ''Registros de idempotência de ajuste são imutáveis.'', 1;
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_MovimentosInsumo_MovimentoOriginalId] ON [MovimentosInsumo] ([MovimentoOriginalId]) WHERE [MovimentoOriginalId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    EXEC(N'ALTER TABLE [MovimentosInsumo] ADD CONSTRAINT [CK_MovimentosInsumo_Contagem_Conciliada] CHECK ([Tipo] <> 6 OR ([QuantidadeContada_ValorBase] = [SaldoPosterior_ValorBase] AND [QuantidadeBase_ValorBase] = ABS([QuantidadeContada_ValorBase] - [SaldoAnterior_ValorBase])))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    EXEC(N'ALTER TABLE [MovimentosInsumo] ADD CONSTRAINT [CK_MovimentosInsumo_Contagem_Valid] CHECK ((([Tipo] = 6 AND [QuantidadeContada_ValorBase] IS NOT NULL AND [QuantidadeContada_UnidadeBase] IS NOT NULL AND [QuantidadeContada_Dimensao] IS NOT NULL AND [QuantidadeContada_ValorBase] >= 0 AND [QuantidadeContada_UnidadeBase] = [QuantidadeBase_UnidadeBase] AND [QuantidadeContada_Dimensao] = [QuantidadeBase_Dimensao] AND (([UnidadeOriginal] = 1 AND [QuantidadeOriginal] = [QuantidadeContada_ValorBase]) OR ([UnidadeOriginal] = 2 AND [QuantidadeOriginal] * 1000 = [QuantidadeContada_ValorBase]) OR ([UnidadeOriginal] = 3 AND [QuantidadeOriginal] = [QuantidadeContada_ValorBase]) OR ([UnidadeOriginal] = 4 AND [QuantidadeOriginal] * 1000 = [QuantidadeContada_ValorBase]) OR ([UnidadeOriginal] = 5 AND [QuantidadeOriginal] = [QuantidadeContada_ValorBase]))) OR ([Tipo] <> 6 AND [QuantidadeContada_ValorBase] IS NULL AND [QuantidadeContada_UnidadeBase] IS NULL AND [QuantidadeContada_Dimensao] IS NULL)))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    EXEC(N'ALTER TABLE [MovimentosInsumo] ADD CONSTRAINT [CK_MovimentosInsumo_Custo_Valid] CHECK (([CustoTotal] IS NULL AND [CustoPorUnidadeBase] IS NULL) OR ([Tipo] IN (1, 2) AND [CustoTotal] IS NOT NULL AND [CustoPorUnidadeBase] IS NOT NULL AND [CustoTotal] >= 0 AND [CustoPorUnidadeBase] >= 0))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    EXEC(N'ALTER TABLE [MovimentosInsumo] ADD CONSTRAINT [CK_MovimentosInsumo_Direcao_Saldo_Valid] CHECK ([Direcao] IN (-1, 1) AND [QuantidadeBase_ValorBase] > 0 AND [SaldoAnterior_ValorBase] >= 0 AND (([Direcao] = 1 AND [SaldoPosterior_ValorBase] = [SaldoAnterior_ValorBase] + [QuantidadeBase_ValorBase]) OR ([Direcao] = -1 AND [SaldoPosterior_ValorBase] = [SaldoAnterior_ValorBase] - [QuantidadeBase_ValorBase] AND [SaldoPosterior_ValorBase] >= 0)) AND [SaldoAnterior_UnidadeBase] = [QuantidadeBase_UnidadeBase] AND [SaldoPosterior_UnidadeBase] = [QuantidadeBase_UnidadeBase] AND [SaldoAnterior_Dimensao] = [QuantidadeBase_Dimensao] AND [SaldoPosterior_Dimensao] = [QuantidadeBase_Dimensao])');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    EXEC(N'ALTER TABLE [MovimentosInsumo] ADD CONSTRAINT [CK_MovimentosInsumo_Estorno_Valid] CHECK (([Tipo] = 7 AND [MovimentoOriginalId] IS NOT NULL AND [MovimentoOriginalId] <> [Id] AND [CustoTotal] IS NULL AND [CustoPorUnidadeBase] IS NULL) OR ([Tipo] <> 7 AND [MovimentoOriginalId] IS NULL))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    EXEC(N'ALTER TABLE [MovimentosInsumo] ADD CONSTRAINT [CK_MovimentosInsumo_Origem_Valid] CHECK ((([Tipo] IN (1, 2) AND (([FormaCompraId] IS NULL AND [FormaCompraNome] IS NULL AND [FatorCompra_ValorBase] IS NULL AND [FatorCompra_UnidadeBase] IS NULL AND [FatorCompra_Dimensao] IS NULL AND [UnidadeOriginal] IS NOT NULL AND [QuantidadeOriginal] > 0) OR ([FormaCompraId] IS NOT NULL AND [FormaCompraNome] IS NOT NULL AND LEN(LTRIM(RTRIM([FormaCompraNome]))) > 0 AND [FatorCompra_ValorBase] > 0 AND [FatorCompra_UnidadeBase] IS NOT NULL AND [FatorCompra_Dimensao] IS NOT NULL AND [UnidadeOriginal] IS NULL AND [QuantidadeOriginal] = FLOOR([QuantidadeOriginal]) AND [FatorCompra_Dimensao] = [QuantidadeBase_Dimensao] AND (([FatorCompra_UnidadeBase] = 1 AND [FatorCompra_Dimensao] = 1) OR ([FatorCompra_UnidadeBase] = 3 AND [FatorCompra_Dimensao] = 2) OR ([FatorCompra_UnidadeBase] = 5 AND [FatorCompra_Dimensao] = 3))))) OR ([Tipo] IN (3, 4, 5, 6, 7) AND [FormaCompraId] IS NULL AND [FormaCompraNome] IS NULL AND [FatorCompra_ValorBase] IS NULL AND [FatorCompra_UnidadeBase] IS NULL AND [FatorCompra_Dimensao] IS NULL AND [UnidadeOriginal] IS NOT NULL AND (([Tipo] = 6 AND [QuantidadeOriginal] >= 0) OR ([Tipo] <> 6 AND [QuantidadeOriginal] > 0)))) AND (([UnidadeOriginal] IS NULL) OR ([UnidadeOriginal] = 1 AND [QuantidadeBase_UnidadeBase] = 1) OR ([UnidadeOriginal] = 2 AND [QuantidadeBase_UnidadeBase] = 1 OR [UnidadeOriginal] IN (3, 4) AND [QuantidadeBase_UnidadeBase] = 3 OR [UnidadeOriginal] = 5 AND [QuantidadeBase_UnidadeBase] = 5)))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    EXEC(N'ALTER TABLE [MovimentosInsumo] ADD CONSTRAINT [CK_MovimentosInsumo_Tipo_Direcao_Valid] CHECK (([Tipo] IN (1, 2) AND [Direcao] = 1) OR ([Tipo] IN (3, 4, 5) AND [Direcao] = -1) OR ([Tipo] IN (6, 7) AND [Direcao] IN (-1, 1)))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    EXEC(N'ALTER TABLE [MovimentosInsumo] ADD CONSTRAINT [CK_MovimentosInsumo_Tipo_Valid] CHECK ([Tipo] IN (1, 2, 3, 4, 5, 6, 7))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    ALTER TABLE [MovimentosInsumo] ADD CONSTRAINT [FK_MovimentosInsumo_MovimentosInsumo_MovimentoOriginalId] FOREIGN KEY ([MovimentoOriginalId]) REFERENCES [MovimentosInsumo] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    EXEC(N'
    CREATE TRIGGER [dbo].[TR_MovimentosInsumo_Estorno_Valid]
    ON [dbo].[MovimentosInsumo]
    AFTER INSERT
    AS
    BEGIN
        SET NOCOUNT ON;
        IF EXISTS
        (
            SELECT 1
            FROM inserted AS [novo]
            LEFT JOIN [dbo].[MovimentosInsumo] AS [original]
                ON [original].[Id] = [novo].[MovimentoOriginalId]
            WHERE [novo].[Tipo] = 7
              AND
              (
                  [original].[Id] IS NULL
                  OR [original].[Tipo] = 7
                  OR [original].[InsumoId] <> [novo].[InsumoId]
                  OR ISNULL([original].[LoteId], ''00000000-0000-0000-0000-000000000000'')
                     <> ISNULL([novo].[LoteId], ''00000000-0000-0000-0000-000000000000'')
                  OR [original].[Direcao] = [novo].[Direcao]
                  OR [original].[QuantidadeBase_ValorBase] <> [novo].[QuantidadeBase_ValorBase]
                  OR [original].[QuantidadeBase_UnidadeBase] <> [novo].[QuantidadeBase_UnidadeBase]
                  OR [original].[QuantidadeBase_Dimensao] <> [novo].[QuantidadeBase_Dimensao]
              )
        )
            THROW 51006, ''O estorno deve compensar uma movimentação original da mesma posição.'', 1;
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261116182802_ImplementarSaidasAjustesEEstornosInsumo', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117082212_PersistirEstoqueProdutosAcabados'
)
BEGIN
    CREATE TABLE [ContagensSemDiferencaProdutoAcabado] (
        [ResponsavelId] uniqueidentifier NOT NULL,
        [ChaveIdempotencia] nvarchar(128) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [FingerprintRequisicao] binary(32) NOT NULL,
        [RegistradoEmUtc] datetimeoffset(7) NOT NULL,
        CONSTRAINT [PK_ContagensSemDiferencaProdutoAcabado] PRIMARY KEY ([ResponsavelId], [ChaveIdempotencia]),
        CONSTRAINT [CK_ContagensSemDiferencaProdutoAcabado_Chave_NotBlank] CHECK (LEN(LTRIM(RTRIM([ChaveIdempotencia]))) > 0),
        CONSTRAINT [CK_ContagensSemDiferencaProdutoAcabado_Responsavel_NotEmpty] CHECK ([ResponsavelId] <> '00000000-0000-0000-0000-000000000000'),
        CONSTRAINT [CK_ContagensSemDiferencaProdutoAcabado_Timestamp_Utc] CHECK (DATEPART(TZOFFSET, [RegistradoEmUtc]) = 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117082212_PersistirEstoqueProdutosAcabados'
)
BEGIN
    CREATE TABLE [LotesProdutoAcabado] (
        [Id] uniqueidentifier NOT NULL,
        [ProdutoVarianteId] uniqueidentifier NOT NULL,
        [Codigo] nvarchar(50) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [DataFabricacao] date NOT NULL,
        [DataValidade] date NOT NULL,
        [OrigemValidade] smallint NOT NULL,
        [PrazoValidadeAplicadoDias] int NULL,
        CONSTRAINT [PK_LotesProdutoAcabado] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_LotesProdutoAcabado_ProdutoVarianteId_Id] UNIQUE ([ProdutoVarianteId], [Id]),
        CONSTRAINT [CK_LotesProdutoAcabado_Codigo_NotBlank] CHECK (LEN(LTRIM(RTRIM([Codigo]))) > 0),
        CONSTRAINT [CK_LotesProdutoAcabado_Validade_NotBeforeFabricacao] CHECK ([DataValidade] >= [DataFabricacao]),
        CONSTRAINT [CK_LotesProdutoAcabado_ValidadeOrigem_Valid] CHECK (([OrigemValidade] = 1 AND [PrazoValidadeAplicadoDias] IS NOT NULL AND [PrazoValidadeAplicadoDias] >= 0) OR ([OrigemValidade] = 2 AND [PrazoValidadeAplicadoDias] IS NULL)),
        CONSTRAINT [FK_LotesProdutoAcabado_ProdutoVariantes_ProdutoVarianteId] FOREIGN KEY ([ProdutoVarianteId]) REFERENCES [ProdutoVariantes] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117082212_PersistirEstoqueProdutosAcabados'
)
BEGIN
    CREATE TABLE [PoliticasEstoqueProdutoVariante] (
        [ProdutoVarianteId] uniqueidentifier NOT NULL,
        [EstoqueMinimo] int NULL,
        [PrazoValidadePadraoDias] int NULL,
        CONSTRAINT [PK_PoliticasEstoqueProdutoVariante] PRIMARY KEY ([ProdutoVarianteId]),
        CONSTRAINT [CK_PoliticasEstoqueProdutoVariante_EstoqueMinimo_NonNegative] CHECK ([EstoqueMinimo] IS NULL OR [EstoqueMinimo] >= 0),
        CONSTRAINT [CK_PoliticasEstoqueProdutoVariante_PrazoValidade_NonNegative] CHECK ([PrazoValidadePadraoDias] IS NULL OR [PrazoValidadePadraoDias] >= 0),
        CONSTRAINT [FK_PoliticasEstoqueProdutoVariante_ProdutoVariantes_ProdutoVarianteId] FOREIGN KEY ([ProdutoVarianteId]) REFERENCES [ProdutoVariantes] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117082212_PersistirEstoqueProdutosAcabados'
)
BEGIN
    CREATE TABLE [MovimentosProdutoAcabado] (
        [Id] uniqueidentifier NOT NULL,
        [ProdutoVarianteId] uniqueidentifier NOT NULL,
        [LoteId] uniqueidentifier NOT NULL,
        [Tipo] smallint NOT NULL,
        [Quantidade] int NOT NULL,
        [CondicaoOrigem] smallint NULL,
        [CondicaoDestino] smallint NULL,
        [QuantidadeContada] int NULL,
        [SaldoAnterior_QuantidadeVendavel] int NOT NULL,
        [SaldoAnterior_QuantidadeDanificada] int NOT NULL,
        [SaldoAnterior_QuantidadeQuarentena] int NOT NULL,
        [SaldoPosterior_QuantidadeVendavel] int NOT NULL,
        [SaldoPosterior_QuantidadeDanificada] int NOT NULL,
        [SaldoPosterior_QuantidadeQuarentena] int NOT NULL,
        [MovimentoOriginalId] uniqueidentifier NULL,
        [ResponsavelId] uniqueidentifier NOT NULL,
        [Motivo] nvarchar(120) NOT NULL,
        [Observacao] nvarchar(500) NULL,
        [RegistradoEmUtc] datetimeoffset(7) NOT NULL,
        [ChaveIdempotencia] nvarchar(128) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [FingerprintRequisicao] binary(32) NOT NULL,
        CONSTRAINT [PK_MovimentosProdutoAcabado] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_MovimentosProdutoAcabado_Chave_NotBlank] CHECK (LEN(LTRIM(RTRIM([ChaveIdempotencia]))) > 0),
        CONSTRAINT [CK_MovimentosProdutoAcabado_Condicoes_Valid] CHECK (([CondicaoOrigem] IS NULL OR [CondicaoOrigem] IN (1, 2, 3)) AND ([CondicaoDestino] IS NULL OR [CondicaoDestino] IN (1, 2, 3)) AND (([CondicaoOrigem] IS NULL AND [CondicaoDestino] IS NOT NULL) OR ([CondicaoOrigem] IS NOT NULL AND [CondicaoDestino] IS NULL) OR ([CondicaoOrigem] IS NOT NULL AND [CondicaoDestino] IS NOT NULL AND [CondicaoOrigem] <> [CondicaoDestino]))),
        CONSTRAINT [CK_MovimentosProdutoAcabado_Contagem_Conciliada] CHECK ([Tipo] <> 6 OR ([CondicaoOrigem] IS NULL AND [CondicaoDestino] = 1 AND [QuantidadeContada] = [SaldoPosterior_QuantidadeVendavel] AND CONVERT(bigint, [Quantidade]) = ABS(CONVERT(bigint, [QuantidadeContada]) - [SaldoAnterior_QuantidadeVendavel])) OR ([CondicaoOrigem] IS NULL AND [CondicaoDestino] = 2 AND [QuantidadeContada] = [SaldoPosterior_QuantidadeDanificada] AND CONVERT(bigint, [Quantidade]) = ABS(CONVERT(bigint, [QuantidadeContada]) - [SaldoAnterior_QuantidadeDanificada])) OR ([CondicaoOrigem] IS NULL AND [CondicaoDestino] = 3 AND [QuantidadeContada] = [SaldoPosterior_QuantidadeQuarentena] AND CONVERT(bigint, [Quantidade]) = ABS(CONVERT(bigint, [QuantidadeContada]) - [SaldoAnterior_QuantidadeQuarentena])) OR ([CondicaoDestino] IS NULL AND [CondicaoOrigem] = 1 AND [QuantidadeContada] = [SaldoPosterior_QuantidadeVendavel] AND CONVERT(bigint, [Quantidade]) = ABS(CONVERT(bigint, [QuantidadeContada]) - [SaldoAnterior_QuantidadeVendavel])) OR ([CondicaoDestino] IS NULL AND [CondicaoOrigem] = 2 AND [QuantidadeContada] = [SaldoPosterior_QuantidadeDanificada] AND CONVERT(bigint, [Quantidade]) = ABS(CONVERT(bigint, [QuantidadeContada]) - [SaldoAnterior_QuantidadeDanificada])) OR ([CondicaoDestino] IS NULL AND [CondicaoOrigem] = 3 AND [QuantidadeContada] = [SaldoPosterior_QuantidadeQuarentena] AND CONVERT(bigint, [Quantidade]) = ABS(CONVERT(bigint, [QuantidadeContada]) - [SaldoAnterior_QuantidadeQuarentena]))),
        CONSTRAINT [CK_MovimentosProdutoAcabado_Estorno_NotSelf] CHECK ([MovimentoOriginalId] IS NULL OR [MovimentoOriginalId] <> [Id]),
        CONSTRAINT [CK_MovimentosProdutoAcabado_Motivo_NotBlank] CHECK (LEN(LTRIM(RTRIM([Motivo]))) > 0),
        CONSTRAINT [CK_MovimentosProdutoAcabado_Quantidade_Positive] CHECK ([Quantidade] > 0),
        CONSTRAINT [CK_MovimentosProdutoAcabado_Responsavel_NotEmpty] CHECK ([ResponsavelId] <> '00000000-0000-0000-0000-000000000000'),
        CONSTRAINT [CK_MovimentosProdutoAcabado_Saldos_NonNegativeAndIntRange] CHECK ([SaldoAnterior_QuantidadeVendavel] >= 0 AND [SaldoAnterior_QuantidadeDanificada] >= 0 AND [SaldoAnterior_QuantidadeQuarentena] >= 0 AND CONVERT(bigint, [SaldoAnterior_QuantidadeVendavel]) + CONVERT(bigint, [SaldoAnterior_QuantidadeDanificada]) + CONVERT(bigint, [SaldoAnterior_QuantidadeQuarentena]) <= 2147483647 AND [SaldoPosterior_QuantidadeVendavel] >= 0 AND [SaldoPosterior_QuantidadeDanificada] >= 0 AND [SaldoPosterior_QuantidadeQuarentena] >= 0 AND CONVERT(bigint, [SaldoPosterior_QuantidadeVendavel]) + CONVERT(bigint, [SaldoPosterior_QuantidadeDanificada]) + CONVERT(bigint, [SaldoPosterior_QuantidadeQuarentena]) <= 2147483647),
        CONSTRAINT [CK_MovimentosProdutoAcabado_Saldos_TransitionValid] CHECK (CONVERT(bigint, [SaldoPosterior_QuantidadeVendavel]) = CASE WHEN [CondicaoOrigem] = 1 THEN CONVERT(bigint, [SaldoAnterior_QuantidadeVendavel]) - [Quantidade] WHEN [CondicaoDestino] = 1 THEN CONVERT(bigint, [SaldoAnterior_QuantidadeVendavel]) + [Quantidade] ELSE [SaldoAnterior_QuantidadeVendavel] END AND CONVERT(bigint, [SaldoPosterior_QuantidadeDanificada]) = CASE WHEN [CondicaoOrigem] = 2 THEN CONVERT(bigint, [SaldoAnterior_QuantidadeDanificada]) - [Quantidade] WHEN [CondicaoDestino] = 2 THEN CONVERT(bigint, [SaldoAnterior_QuantidadeDanificada]) + [Quantidade] ELSE [SaldoAnterior_QuantidadeDanificada] END AND CONVERT(bigint, [SaldoPosterior_QuantidadeQuarentena]) = CASE WHEN [CondicaoOrigem] = 3 THEN CONVERT(bigint, [SaldoAnterior_QuantidadeQuarentena]) - [Quantidade] WHEN [CondicaoDestino] = 3 THEN CONVERT(bigint, [SaldoAnterior_QuantidadeQuarentena]) + [Quantidade] ELSE [SaldoAnterior_QuantidadeQuarentena] END),
        CONSTRAINT [CK_MovimentosProdutoAcabado_Timestamps_Utc] CHECK (DATEPART(TZOFFSET, [RegistradoEmUtc]) = 0),
        CONSTRAINT [CK_MovimentosProdutoAcabado_Tipo_DadosValid] CHECK ((([Tipo] IN (1, 2) AND [CondicaoOrigem] IS NULL AND [CondicaoDestino] IS NOT NULL AND [QuantidadeContada] IS NULL AND [MovimentoOriginalId] IS NULL) OR ([Tipo] IN (3, 4, 5) AND [CondicaoOrigem] IS NOT NULL AND [CondicaoDestino] IS NULL AND [QuantidadeContada] IS NULL AND [MovimentoOriginalId] IS NULL) OR ([Tipo] = 6 AND (([CondicaoOrigem] IS NULL AND [CondicaoDestino] IS NOT NULL) OR ([CondicaoOrigem] IS NOT NULL AND [CondicaoDestino] IS NULL)) AND [QuantidadeContada] >= 0 AND [MovimentoOriginalId] IS NULL) OR ([Tipo] = 7 AND [CondicaoOrigem] IS NOT NULL AND [CondicaoDestino] IS NOT NULL AND [QuantidadeContada] IS NULL AND [MovimentoOriginalId] IS NULL) OR ([Tipo] = 8 AND [MovimentoOriginalId] IS NOT NULL AND [QuantidadeContada] IS NULL))),
        CONSTRAINT [CK_MovimentosProdutoAcabado_Contagem_NotNull] CHECK ([Tipo] <> 6 OR [QuantidadeContada] IS NOT NULL),
        CONSTRAINT [CK_MovimentosProdutoAcabado_Tipo_Valid] CHECK ([Tipo] IN (1, 2, 3, 4, 5, 6, 7, 8)),
        CONSTRAINT [FK_MovimentosProdutoAcabado_LotesProdutoAcabado_ProdutoVarianteId_LoteId] FOREIGN KEY ([ProdutoVarianteId], [LoteId]) REFERENCES [LotesProdutoAcabado] ([ProdutoVarianteId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MovimentosProdutoAcabado_MovimentosProdutoAcabado_MovimentoOriginalId] FOREIGN KEY ([MovimentoOriginalId]) REFERENCES [MovimentosProdutoAcabado] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117082212_PersistirEstoqueProdutosAcabados'
)
BEGIN
    CREATE TABLE [SaldosProdutoAcabado] (
        [Id] uniqueidentifier NOT NULL,
        [ProdutoVarianteId] uniqueidentifier NOT NULL,
        [LoteId] uniqueidentifier NOT NULL,
        [QuantidadeVendavel] int NOT NULL,
        [QuantidadeDanificada] int NOT NULL,
        [QuantidadeQuarentena] int NOT NULL,
        [Versao] rowversion NOT NULL,
        CONSTRAINT [PK_SaldosProdutoAcabado] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_SaldosProdutoAcabado_QuantidadeFisica_IntRange] CHECK (CONVERT(bigint, [QuantidadeVendavel]) + CONVERT(bigint, [QuantidadeDanificada]) + CONVERT(bigint, [QuantidadeQuarentena]) <= 2147483647),
        CONSTRAINT [CK_SaldosProdutoAcabado_Quantidades_NonNegative] CHECK ([QuantidadeVendavel] >= 0 AND [QuantidadeDanificada] >= 0 AND [QuantidadeQuarentena] >= 0),
        CONSTRAINT [FK_SaldosProdutoAcabado_LotesProdutoAcabado_ProdutoVarianteId_LoteId] FOREIGN KEY ([ProdutoVarianteId], [LoteId]) REFERENCES [LotesProdutoAcabado] ([ProdutoVarianteId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117082212_PersistirEstoqueProdutosAcabados'
)
BEGIN
    CREATE INDEX [IX_LotesProdutoAcabado_ProdutoVarianteId_DataValidade] ON [LotesProdutoAcabado] ([ProdutoVarianteId], [DataValidade]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117082212_PersistirEstoqueProdutosAcabados'
)
BEGIN
    CREATE UNIQUE INDEX [UX_LotesProdutoAcabado_Codigo] ON [LotesProdutoAcabado] ([Codigo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117082212_PersistirEstoqueProdutosAcabados'
)
BEGIN
    CREATE INDEX [IX_MovimentosProdutoAcabado_ProdutoVarianteId_LoteId_RegistradoEmUtc] ON [MovimentosProdutoAcabado] ([ProdutoVarianteId], [LoteId], [RegistradoEmUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117082212_PersistirEstoqueProdutosAcabados'
)
BEGIN
    CREATE INDEX [IX_MovimentosProdutoAcabado_ProdutoVarianteId_RegistradoEmUtc] ON [MovimentosProdutoAcabado] ([ProdutoVarianteId], [RegistradoEmUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117082212_PersistirEstoqueProdutosAcabados'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_MovimentosProdutoAcabado_MovimentoOriginalId] ON [MovimentosProdutoAcabado] ([MovimentoOriginalId]) WHERE [MovimentoOriginalId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117082212_PersistirEstoqueProdutosAcabados'
)
BEGIN
    CREATE UNIQUE INDEX [UX_MovimentosProdutoAcabado_ResponsavelId_ChaveIdempotencia] ON [MovimentosProdutoAcabado] ([ResponsavelId], [ChaveIdempotencia]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117082212_PersistirEstoqueProdutosAcabados'
)
BEGIN
    CREATE UNIQUE INDEX [UX_SaldosProdutoAcabado_ProdutoVarianteId_LoteId] ON [SaldosProdutoAcabado] ([ProdutoVarianteId], [LoteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117082212_PersistirEstoqueProdutosAcabados'
)
BEGIN
    EXEC(N'
    CREATE TRIGGER [dbo].[TR_MovimentosProdutoAcabado_Estorno_Valid]
    ON [dbo].[MovimentosProdutoAcabado]
    AFTER INSERT
    AS
    BEGIN
        SET NOCOUNT ON;
        IF EXISTS
        (
            SELECT 1
            FROM inserted AS [novo]
            LEFT JOIN [dbo].[MovimentosProdutoAcabado] AS [original]
                ON [original].[Id] = [novo].[MovimentoOriginalId]
            WHERE [novo].[Tipo] = 8
              AND
              (
                  [original].[Id] IS NULL
                  OR [original].[Tipo] = 8
                  OR [original].[ProdutoVarianteId] <> [novo].[ProdutoVarianteId]
                  OR [original].[LoteId] <> [novo].[LoteId]
                  OR [original].[Quantidade] <> [novo].[Quantidade]
                  OR ISNULL([original].[CondicaoDestino], 0)
                     <> ISNULL([novo].[CondicaoOrigem], 0)
                  OR ISNULL([original].[CondicaoOrigem], 0)
                     <> ISNULL([novo].[CondicaoDestino], 0)
              )
        )
            THROW 51007, ''O estorno deve compensar um movimento da mesma variante e lote.'', 1;
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117082212_PersistirEstoqueProdutosAcabados'
)
BEGIN
    EXEC(N'
    CREATE TRIGGER [dbo].[TR_MovimentosProdutoAcabado_AppendOnly]
    ON [dbo].[MovimentosProdutoAcabado]
    AFTER UPDATE, DELETE
    AS
    BEGIN
        SET NOCOUNT ON;
        THROW 51008, ''Movimentos de produto acabado são imutáveis.'', 1;
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117082212_PersistirEstoqueProdutosAcabados'
)
BEGIN
    EXEC(N'
    CREATE TRIGGER [dbo].[TR_ContagensSemDiferencaProdutoAcabado_AppendOnly]
    ON [dbo].[ContagensSemDiferencaProdutoAcabado]
    AFTER UPDATE, DELETE
    AS
    BEGIN
        SET NOCOUNT ON;
        THROW 51009, ''Registros de idempotência são imutáveis.'', 1;
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261117082212_PersistirEstoqueProdutosAcabados'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261117082212_PersistirEstoqueProdutosAcabados', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118042020_PersistirReservasProdutoAcabado'
)
BEGIN
    CREATE TABLE [ReservasProdutoAcabado] (
        [Id] uniqueidentifier NOT NULL,
        [PedidoId] uniqueidentifier NOT NULL,
        [ProdutoVarianteId] uniqueidentifier NOT NULL,
        [LoteId] uniqueidentifier NOT NULL,
        [Quantidade] int NOT NULL,
        [CriadaEmUtc] datetimeoffset(7) NOT NULL,
        [ExpiraEmUtc] datetimeoffset(7) NOT NULL,
        [Estado] smallint NOT NULL,
        [ConfirmadaEmUtc] datetimeoffset(7) NULL,
        [EncerradaEmUtc] datetimeoffset(7) NULL,
        [MotivoEncerramento] nvarchar(max) NULL,
        [Versao] rowversion NOT NULL,
        CONSTRAINT [PK_ReservasProdutoAcabado] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ReservasProdutoAcabado_Cronologia_Valid] CHECK (([ConfirmadaEmUtc] IS NULL OR ([ConfirmadaEmUtc] >= [CriadaEmUtc] AND [ConfirmadaEmUtc] < [ExpiraEmUtc])) AND ([EncerradaEmUtc] IS NULL OR [EncerradaEmUtc] >= COALESCE([ConfirmadaEmUtc], [CriadaEmUtc]))),
        CONSTRAINT [CK_ReservasProdutoAcabado_Estado_Valid] CHECK (([Estado] = 0 AND [ConfirmadaEmUtc] IS NULL AND [EncerradaEmUtc] IS NULL) OR ([Estado] = 1 AND [ConfirmadaEmUtc] IS NOT NULL AND [EncerradaEmUtc] IS NULL) OR ([Estado] = 2 AND [EncerradaEmUtc] IS NOT NULL AND ([ConfirmadaEmUtc] IS NOT NULL OR [EncerradaEmUtc] < [ExpiraEmUtc])) OR ([Estado] = 3 AND [ConfirmadaEmUtc] IS NULL AND [EncerradaEmUtc] IS NOT NULL AND [EncerradaEmUtc] >= [ExpiraEmUtc]) OR ([Estado] = 4 AND [ConfirmadaEmUtc] IS NOT NULL AND [EncerradaEmUtc] IS NOT NULL)),
        CONSTRAINT [CK_ReservasProdutoAcabado_Identificadores_NotEmpty] CHECK ([Id] <> '00000000-0000-0000-0000-000000000000' AND [PedidoId] <> '00000000-0000-0000-0000-000000000000' AND [ProdutoVarianteId] <> '00000000-0000-0000-0000-000000000000' AND [LoteId] <> '00000000-0000-0000-0000-000000000000'),
        CONSTRAINT [CK_ReservasProdutoAcabado_Motivo_Valid] CHECK (([Estado] = 2 AND [MotivoEncerramento] IS NOT NULL AND LEN(LTRIM(RTRIM([MotivoEncerramento]))) > 0) OR ([Estado] <> 2 AND [MotivoEncerramento] IS NULL)),
        CONSTRAINT [CK_ReservasProdutoAcabado_Prazo_24Horas] CHECK (DATEDIFF_BIG(hour, [CriadaEmUtc], [ExpiraEmUtc]) = 24 AND CAST([CriadaEmUtc] AS time(7)) = CAST([ExpiraEmUtc] AS time(7))),
        CONSTRAINT [CK_ReservasProdutoAcabado_Quantidade_Positive] CHECK ([Quantidade] > 0),
        CONSTRAINT [CK_ReservasProdutoAcabado_Timestamps_Utc] CHECK (DATEPART(TZOFFSET, [CriadaEmUtc]) = 0 AND DATEPART(TZOFFSET, [ExpiraEmUtc]) = 0 AND ([ConfirmadaEmUtc] IS NULL OR DATEPART(TZOFFSET, [ConfirmadaEmUtc]) = 0) AND ([EncerradaEmUtc] IS NULL OR DATEPART(TZOFFSET, [EncerradaEmUtc]) = 0)),
        CONSTRAINT [FK_ReservasProdutoAcabado_LotesProdutoAcabado_ProdutoVarianteId_LoteId] FOREIGN KEY ([ProdutoVarianteId], [LoteId]) REFERENCES [LotesProdutoAcabado] ([ProdutoVarianteId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118042020_PersistirReservasProdutoAcabado'
)
BEGIN
    CREATE INDEX [IX_ReservasProdutoAcabado_Estado_ExpiraEmUtc] ON [ReservasProdutoAcabado] ([Estado], [ExpiraEmUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118042020_PersistirReservasProdutoAcabado'
)
BEGIN
    CREATE INDEX [IX_ReservasProdutoAcabado_PedidoId] ON [ReservasProdutoAcabado] ([PedidoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118042020_PersistirReservasProdutoAcabado'
)
BEGIN
    CREATE INDEX [IX_ReservasProdutoAcabado_ProdutoVarianteId_LoteId_Estado] ON [ReservasProdutoAcabado] ([ProdutoVarianteId], [LoteId], [Estado]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118042020_PersistirReservasProdutoAcabado'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261118042020_PersistirReservasProdutoAcabado', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118044605_CompartilharPrazoReservasPorPedido'
)
BEGIN
    IF EXISTS (
        SELECT [PedidoId]
        FROM [ReservasProdutoAcabado] WITH (TABLOCKX, HOLDLOCK)
        GROUP BY [PedidoId]
        HAVING MIN([ExpiraEmUtc]) <> MAX([ExpiraEmUtc])
    )
        THROW 51001, 'Existem pedidos com prazos de reserva divergentes. Reconcilie antes de migrar.', 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118044605_CompartilharPrazoReservasPorPedido'
)
BEGIN
    ALTER TABLE [ReservasProdutoAcabado] DROP CONSTRAINT [CK_ReservasProdutoAcabado_Prazo_24Horas];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118044605_CompartilharPrazoReservasPorPedido'
)
BEGIN
    EXEC(N'ALTER TABLE [ReservasProdutoAcabado] ADD CONSTRAINT [CK_ReservasProdutoAcabado_Prazo_Ate24Horas] CHECK ([ExpiraEmUtc] > [CriadaEmUtc] AND (DATEDIFF_BIG(hour, [CriadaEmUtc], [ExpiraEmUtc]) < 24 OR (DATEDIFF_BIG(hour, [CriadaEmUtc], [ExpiraEmUtc]) = 24 AND CAST([ExpiraEmUtc] AS time(7)) <= CAST([CriadaEmUtc] AS time(7)))))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118044605_CompartilharPrazoReservasPorPedido'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261118044605_CompartilharPrazoReservasPorPedido', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118045526_VincularMovimentosRetiradaAsReservas'
)
BEGIN
    ALTER TABLE [MovimentosProdutoAcabado] ADD [ReservaProdutoAcabadoId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118045526_VincularMovimentosRetiradaAsReservas'
)
BEGIN
    ALTER TABLE [ReservasProdutoAcabado] ADD CONSTRAINT [AK_ReservasProdutoAcabado_Id_ProdutoVarianteId_LoteId_Quantidade] UNIQUE ([Id], [ProdutoVarianteId], [LoteId], [Quantidade]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118045526_VincularMovimentosRetiradaAsReservas'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_MovimentosProdutoAcabado_Reserva_Retirada] ON [MovimentosProdutoAcabado] ([ReservaProdutoAcabadoId], [ProdutoVarianteId], [LoteId], [Quantidade]) WHERE [ReservaProdutoAcabadoId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118045526_VincularMovimentosRetiradaAsReservas'
)
BEGIN
    EXEC(N'ALTER TABLE [MovimentosProdutoAcabado] ADD CONSTRAINT [CK_MovimentosProdutoAcabado_Reserva_SaidaVendavel] CHECK ([ReservaProdutoAcabadoId] IS NULL OR ([Tipo] = 3 AND [CondicaoOrigem] IS NOT NULL AND [CondicaoOrigem] = 1 AND [CondicaoDestino] IS NULL))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118045526_VincularMovimentosRetiradaAsReservas'
)
BEGIN
    ALTER TABLE [MovimentosProdutoAcabado] ADD CONSTRAINT [FK_MovimentosProdutoAcabado_Reserva_Retirada] FOREIGN KEY ([ReservaProdutoAcabadoId], [ProdutoVarianteId], [LoteId], [Quantidade]) REFERENCES [ReservasProdutoAcabado] ([Id], [ProdutoVarianteId], [LoteId], [Quantidade]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118045526_VincularMovimentosRetiradaAsReservas'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261118045526_VincularMovimentosRetiradaAsReservas', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118063455_PersistirPedidosCompra'
)
BEGIN
    CREATE TABLE [Pedidos] (
        [Id] uniqueidentifier NOT NULL,
        [ClienteId] uniqueidentifier NOT NULL,
        [CriadoEmUtc] datetimeoffset NOT NULL,
        [PrazoPagamentoEmUtc] datetimeoffset NOT NULL,
        [Situacao] smallint NOT NULL,
        [ModalidadeEntrega] smallint NOT NULL,
        [TotalCentavos] bigint NOT NULL,
        [PagamentoConfirmadoEmUtc] datetimeoffset NULL,
        [PagamentoConfirmadoPorId] uniqueidentifier NULL,
        [PreparacaoIniciadaEmUtc] datetimeoffset NULL,
        [PreparacaoIniciadaPorId] uniqueidentifier NULL,
        [RetiradaAutorizadaEmUtc] datetimeoffset NULL,
        [RetiradaAutorizadaPorId] uniqueidentifier NULL,
        [EncerradoEmUtc] datetimeoffset NULL,
        [EncerradoPorId] uniqueidentifier NULL,
        [MotivoCancelamento] nvarchar(500) NULL,
        [Versao] rowversion NOT NULL,
        CONSTRAINT [PK_Pedidos] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Pedidos_Auditoria_Valid] CHECK (([PagamentoConfirmadoEmUtc] IS NULL AND [PagamentoConfirmadoPorId] IS NULL OR ([PagamentoConfirmadoEmUtc] IS NOT NULL AND [PagamentoConfirmadoPorId] IS NOT NULL AND [PagamentoConfirmadoPorId] <> '00000000-0000-0000-0000-000000000000' AND DATEPART(TZOFFSET, [PagamentoConfirmadoEmUtc]) = 0)) AND ([PreparacaoIniciadaEmUtc] IS NULL AND [PreparacaoIniciadaPorId] IS NULL OR ([PreparacaoIniciadaEmUtc] IS NOT NULL AND [PreparacaoIniciadaPorId] IS NOT NULL AND [PreparacaoIniciadaPorId] <> '00000000-0000-0000-0000-000000000000' AND DATEPART(TZOFFSET, [PreparacaoIniciadaEmUtc]) = 0)) AND ([RetiradaAutorizadaEmUtc] IS NULL AND [RetiradaAutorizadaPorId] IS NULL OR ([RetiradaAutorizadaEmUtc] IS NOT NULL AND [RetiradaAutorizadaPorId] IS NOT NULL AND [RetiradaAutorizadaPorId] <> '00000000-0000-0000-0000-000000000000' AND DATEPART(TZOFFSET, [RetiradaAutorizadaEmUtc]) = 0))),
        CONSTRAINT [CK_Pedidos_Cronologia_Valid] CHECK (([PagamentoConfirmadoEmUtc] IS NULL OR ([PagamentoConfirmadoEmUtc] >= [CriadoEmUtc] AND [PagamentoConfirmadoEmUtc] < [PrazoPagamentoEmUtc])) AND ([PreparacaoIniciadaEmUtc] IS NULL OR ([PagamentoConfirmadoEmUtc] IS NOT NULL AND [PreparacaoIniciadaEmUtc] >= [PagamentoConfirmadoEmUtc])) AND ([RetiradaAutorizadaEmUtc] IS NULL OR ([PreparacaoIniciadaEmUtc] IS NOT NULL AND [RetiradaAutorizadaEmUtc] >= [PreparacaoIniciadaEmUtc])) AND ([EncerradoEmUtc] IS NULL OR (DATEPART(TZOFFSET, [EncerradoEmUtc]) = 0 AND [EncerradoEmUtc] >= COALESCE([RetiradaAutorizadaEmUtc], [PreparacaoIniciadaEmUtc], [PagamentoConfirmadoEmUtc], [CriadoEmUtc])))),
        CONSTRAINT [CK_Pedidos_Encerramento_Valid] CHECK ((([Situacao] IN (5, 6) AND [EncerradoPorId] IS NOT NULL AND [EncerradoPorId] <> '00000000-0000-0000-0000-000000000000') OR ([Situacao] NOT IN (5, 6) AND [EncerradoPorId] IS NULL)) AND (([Situacao] = 6 AND [MotivoCancelamento] IS NOT NULL AND LEN(LTRIM(RTRIM([MotivoCancelamento]))) > 0) OR ([Situacao] <> 6 AND [MotivoCancelamento] IS NULL))),
        CONSTRAINT [CK_Pedidos_Identificadores_NotEmpty] CHECK ([Id] <> '00000000-0000-0000-0000-000000000000' AND [ClienteId] <> '00000000-0000-0000-0000-000000000000'),
        CONSTRAINT [CK_Pedidos_Modalidade_Valid] CHECK ([ModalidadeEntrega] = 1),
        CONSTRAINT [CK_Pedidos_Prazo_Utc24Horas] CHECK (DATEPART(TZOFFSET, [CriadoEmUtc]) = 0 AND DATEPART(TZOFFSET, [PrazoPagamentoEmUtc]) = 0 AND DATEDIFF_BIG(hour, [CriadoEmUtc], [PrazoPagamentoEmUtc]) = 24 AND CAST([CriadoEmUtc] AS time(7)) = CAST([PrazoPagamentoEmUtc] AS time(7))),
        CONSTRAINT [CK_Pedidos_Situacao_Valid] CHECK (([Situacao] = 1 AND [PagamentoConfirmadoEmUtc] IS NULL AND [EncerradoEmUtc] IS NULL) OR ([Situacao] = 2 AND [PagamentoConfirmadoEmUtc] IS NOT NULL AND [PreparacaoIniciadaEmUtc] IS NULL AND [EncerradoEmUtc] IS NULL) OR ([Situacao] = 3 AND [PreparacaoIniciadaEmUtc] IS NOT NULL AND [RetiradaAutorizadaEmUtc] IS NULL AND [EncerradoEmUtc] IS NULL) OR ([Situacao] = 4 AND [RetiradaAutorizadaEmUtc] IS NOT NULL AND [EncerradoEmUtc] IS NULL) OR ([Situacao] = 5 AND [RetiradaAutorizadaEmUtc] IS NOT NULL AND [EncerradoEmUtc] IS NOT NULL) OR ([Situacao] = 6 AND [EncerradoEmUtc] IS NOT NULL AND ([PagamentoConfirmadoEmUtc] IS NOT NULL OR [EncerradoEmUtc] < [PrazoPagamentoEmUtc])) OR ([Situacao] = 7 AND [PagamentoConfirmadoEmUtc] IS NULL AND [EncerradoEmUtc] IS NOT NULL AND [EncerradoEmUtc] >= [PrazoPagamentoEmUtc])),
        CONSTRAINT [CK_Pedidos_Total_NonNegative] CHECK ([TotalCentavos] >= 0),
        CONSTRAINT [FK_Pedidos_ClientePerfis_ClienteId] FOREIGN KEY ([ClienteId]) REFERENCES [ClientePerfis] ([UserId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118063455_PersistirPedidosCompra'
)
BEGIN
    CREATE TABLE [ItensPedido] (
        [Id] uniqueidentifier NOT NULL,
        [PedidoId] uniqueidentifier NOT NULL,
        [ProdutoId] uniqueidentifier NOT NULL,
        [ProdutoVarianteId] uniqueidentifier NOT NULL,
        [NomeProduto] nvarchar(200) NOT NULL,
        [NomeVariante] nvarchar(100) NOT NULL,
        [Quantidade] int NOT NULL,
        [PrecoUnitarioCentavos] bigint NOT NULL,
        CONSTRAINT [PK_ItensPedido] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ItensPedido_Identificadores_NotEmpty] CHECK ([Id] <> '00000000-0000-0000-0000-000000000000' AND [PedidoId] <> '00000000-0000-0000-0000-000000000000' AND [ProdutoId] <> '00000000-0000-0000-0000-000000000000' AND [ProdutoVarianteId] <> '00000000-0000-0000-0000-000000000000'),
        CONSTRAINT [CK_ItensPedido_Nomes_NotBlank] CHECK (LEN(LTRIM(RTRIM([NomeProduto]))) > 0 AND LEN(LTRIM(RTRIM([NomeVariante]))) > 0),
        CONSTRAINT [CK_ItensPedido_PrecoCentavos_Valid] CHECK ([PrecoUnitarioCentavos] >= 0 AND [PrecoUnitarioCentavos] <= CONVERT(bigint, 9223372036854775807) / NULLIF(CONVERT(bigint, [Quantidade]), 0)),
        CONSTRAINT [CK_ItensPedido_Quantidade_Positive] CHECK ([Quantidade] > 0),
        CONSTRAINT [FK_ItensPedido_Pedidos_PedidoId] FOREIGN KEY ([PedidoId]) REFERENCES [Pedidos] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ItensPedido_ProdutoVariantes_ProdutoId_ProdutoVarianteId] FOREIGN KEY ([ProdutoId], [ProdutoVarianteId]) REFERENCES [ProdutoVariantes] ([ProdutoId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118063455_PersistirPedidosCompra'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ItensPedido_PedidoId_ProdutoVarianteId] ON [ItensPedido] ([PedidoId], [ProdutoVarianteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118063455_PersistirPedidosCompra'
)
BEGIN
    CREATE INDEX [IX_ItensPedido_ProdutoId_ProdutoVarianteId] ON [ItensPedido] ([ProdutoId], [ProdutoVarianteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118063455_PersistirPedidosCompra'
)
BEGIN
    CREATE INDEX [IX_Pedidos_ClienteId_CriadoEmUtc] ON [Pedidos] ([ClienteId], [CriadoEmUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118063455_PersistirPedidosCompra'
)
BEGIN
    CREATE INDEX [IX_Pedidos_Situacao_PrazoPagamentoEmUtc] ON [Pedidos] ([Situacao], [PrazoPagamentoEmUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118063455_PersistirPedidosCompra'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261118063455_PersistirPedidosCompra', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118064630_IdempotenciaCriacaoPedido'
)
BEGIN
    ALTER TABLE [Pedidos] ADD [ChaveIdempotencia] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118064630_IdempotenciaCriacaoPedido'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Pedidos_ClienteId_ChaveIdempotencia] ON [Pedidos] ([ClienteId], [ChaveIdempotencia]) WHERE [ChaveIdempotencia] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118064630_IdempotenciaCriacaoPedido'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261118064630_IdempotenciaCriacaoPedido', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118233316_ConfigurarPixManual'
)
BEGIN
    CREATE TABLE [ConfiguracoesPixManual] (
        [Id] int NOT NULL,
        [TipoChave] int NOT NULL,
        [ChavePix] nvarchar(77) NOT NULL,
        [NomeRecebedor] nvarchar(150) NOT NULL,
        [InstrucoesAdicionais] nvarchar(500) NULL,
        CONSTRAINT [PK_ConfiguracoesPixManual] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ConfiguracoesPixManual_Singleton] CHECK ([Id] = 1),
        CONSTRAINT [CK_ConfiguracoesPixManual_Tipo] CHECK ([TipoChave] IN (1, 2, 3))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118233316_ConfigurarPixManual'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261118233316_ConfigurarPixManual', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119021456_AceitarCnpjNoPixManual'
)
BEGIN
    ALTER TABLE [ConfiguracoesPixManual] DROP CONSTRAINT [CK_ConfiguracoesPixManual_Tipo];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119021456_AceitarCnpjNoPixManual'
)
BEGIN
    EXEC(N'ALTER TABLE [ConfiguracoesPixManual] ADD CONSTRAINT [CK_ConfiguracoesPixManual_Tipo] CHECK ([TipoChave] IN (1, 2, 3, 4))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119021456_AceitarCnpjNoPixManual'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119021456_AceitarCnpjNoPixManual', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119062314_CadastrarFornecedores'
)
BEGIN
    CREATE TABLE [Fornecedores] (
        [Id] uniqueidentifier NOT NULL,
        [Nome] nvarchar(120) NOT NULL,
        [NomeNormalizado] nvarchar(120) NOT NULL,
        [Telefone] nvarchar(30) NULL,
        [Email] nvarchar(254) NULL,
        [Observacoes] nvarchar(1000) NULL,
        [Ativo] bit NOT NULL,
        [CriadoEmUtc] datetimeoffset NOT NULL,
        [AtualizadoEmUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Fornecedores] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119062314_CadastrarFornecedores'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Fornecedores_NomeNormalizado] ON [Fornecedores] ([NomeNormalizado]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119062314_CadastrarFornecedores'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119062314_CadastrarFornecedores', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119063707_CriarComprasMateriasPrimas'
)
BEGIN
    CREATE TABLE [ComprasMateriasPrimas] (
        [Id] uniqueidentifier NOT NULL,
        [FornecedorId] uniqueidentifier NOT NULL,
        [NomeFornecedor] nvarchar(120) NOT NULL,
        [DataCompra] date NOT NULL,
        [Situacao] nvarchar(20) NOT NULL,
        [Total] decimal(18,2) NULL,
        [CriadoPorId] uniqueidentifier NOT NULL,
        [AtualizadoPorId] uniqueidentifier NOT NULL,
        [CriadoEmUtc] datetimeoffset NOT NULL,
        [AtualizadoEmUtc] datetimeoffset NOT NULL,
        [CanceladoEmUtc] datetimeoffset NULL,
        [Versao] uniqueidentifier NOT NULL,
        [ChaveCriacao] uniqueidentifier NOT NULL,
        [ImpressaoCriacao] nchar(64) NOT NULL,
        CONSTRAINT [PK_ComprasMateriasPrimas] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ComprasMateriasPrimas_Fornecedores_FornecedorId] FOREIGN KEY ([FornecedorId]) REFERENCES [Fornecedores] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119063707_CriarComprasMateriasPrimas'
)
BEGIN
    CREATE TABLE [LinhasCompraMateriaPrima] (
        [Id] uniqueidentifier NOT NULL,
        [Ordem] int NOT NULL,
        [Kit] nvarchar(120) NULL,
        [Quantidade] decimal(18,6) NOT NULL,
        [ValorTotal] decimal(18,2) NULL,
        [CompraId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_LinhasCompraMateriaPrima] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_LinhasCompraMateriaPrima_ComprasMateriasPrimas_CompraId] FOREIGN KEY ([CompraId]) REFERENCES [ComprasMateriasPrimas] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119063707_CriarComprasMateriasPrimas'
)
BEGIN
    CREATE TABLE [ComponentesCompraMateriaPrima] (
        [Id] uniqueidentifier NOT NULL,
        [Ordem] int NOT NULL,
        [InsumoId] uniqueidentifier NOT NULL,
        [NomeInsumo] nvarchar(200) NOT NULL,
        [ApresentacaoId] uniqueidentifier NULL,
        [NomeApresentacao] nvarchar(100) NULL,
        [Quantidade] decimal(18,6) NOT NULL,
        [Fator] decimal(18,6) NULL,
        [QuantidadeBase] decimal(18,6) NOT NULL,
        [UnidadeBase] nvarchar(20) NOT NULL,
        [LinhaId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ComponentesCompraMateriaPrima] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ComponentesCompraMateriaPrima_FormasCompraInsumo_ApresentacaoId] FOREIGN KEY ([ApresentacaoId]) REFERENCES [FormasCompraInsumo] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ComponentesCompraMateriaPrima_InsumosEstoque_InsumoId] FOREIGN KEY ([InsumoId]) REFERENCES [InsumosEstoque] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ComponentesCompraMateriaPrima_LinhasCompraMateriaPrima_LinhaId] FOREIGN KEY ([LinhaId]) REFERENCES [LinhasCompraMateriaPrima] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119063707_CriarComprasMateriasPrimas'
)
BEGIN
    CREATE INDEX [IX_ComponentesCompraMateriaPrima_ApresentacaoId] ON [ComponentesCompraMateriaPrima] ([ApresentacaoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119063707_CriarComprasMateriasPrimas'
)
BEGIN
    CREATE INDEX [IX_ComponentesCompraMateriaPrima_InsumoId] ON [ComponentesCompraMateriaPrima] ([InsumoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119063707_CriarComprasMateriasPrimas'
)
BEGIN
    CREATE INDEX [IX_ComponentesCompraMateriaPrima_LinhaId] ON [ComponentesCompraMateriaPrima] ([LinhaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119063707_CriarComprasMateriasPrimas'
)
BEGIN
    CREATE INDEX [IX_ComprasMateriasPrimas_DataCompra_Id] ON [ComprasMateriasPrimas] ([DataCompra], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119063707_CriarComprasMateriasPrimas'
)
BEGIN
    CREATE INDEX [IX_ComprasMateriasPrimas_FornecedorId] ON [ComprasMateriasPrimas] ([FornecedorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119063707_CriarComprasMateriasPrimas'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ComprasMateriasPrimas_Criacao] ON [ComprasMateriasPrimas] ([CriadoPorId], [ChaveCriacao]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119063707_CriarComprasMateriasPrimas'
)
BEGIN
    CREATE INDEX [IX_LinhasCompraMateriaPrima_CompraId] ON [LinhasCompraMateriaPrima] ([CompraId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119063707_CriarComprasMateriasPrimas'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119063707_CriarComprasMateriasPrimas', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119065116_ReceberComprasMateriasPrimas'
)
BEGIN
    ALTER TABLE [ComprasMateriasPrimas] ADD [ChaveRecebimento] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119065116_ReceberComprasMateriasPrimas'
)
BEGIN
    ALTER TABLE [ComprasMateriasPrimas] ADD [ImpressaoRecebimento] nchar(64) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119065116_ReceberComprasMateriasPrimas'
)
BEGIN
    ALTER TABLE [ComprasMateriasPrimas] ADD [RecebidaEmUtc] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119065116_ReceberComprasMateriasPrimas'
)
BEGIN
    ALTER TABLE [ComprasMateriasPrimas] ADD [RecebidaPorId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119065116_ReceberComprasMateriasPrimas'
)
BEGIN
    CREATE TABLE [EntradasRecebimentoCompra] (
        [ComponenteId] uniqueidentifier NOT NULL,
        [CompraId] uniqueidentifier NOT NULL,
        [LinhaId] uniqueidentifier NOT NULL,
        [MovimentoId] uniqueidentifier NOT NULL,
        [Ordem] int NOT NULL,
        CONSTRAINT [PK_EntradasRecebimentoCompra] PRIMARY KEY ([ComponenteId]),
        CONSTRAINT [FK_EntradasRecebimentoCompra_ComponentesCompraMateriaPrima_ComponenteId] FOREIGN KEY ([ComponenteId]) REFERENCES [ComponentesCompraMateriaPrima] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_EntradasRecebimentoCompra_ComprasMateriasPrimas_CompraId] FOREIGN KEY ([CompraId]) REFERENCES [ComprasMateriasPrimas] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_EntradasRecebimentoCompra_LinhasCompraMateriaPrima_LinhaId] FOREIGN KEY ([LinhaId]) REFERENCES [LinhasCompraMateriaPrima] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_EntradasRecebimentoCompra_MovimentosInsumo_MovimentoId] FOREIGN KEY ([MovimentoId]) REFERENCES [MovimentosInsumo] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119065116_ReceberComprasMateriasPrimas'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ComprasMateriasPrimas_RecebidaPorId_ChaveRecebimento] ON [ComprasMateriasPrimas] ([RecebidaPorId], [ChaveRecebimento]) WHERE [RecebidaPorId] IS NOT NULL AND [ChaveRecebimento] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119065116_ReceberComprasMateriasPrimas'
)
BEGIN
    CREATE UNIQUE INDEX [IX_EntradasRecebimentoCompra_CompraId_Ordem] ON [EntradasRecebimentoCompra] ([CompraId], [Ordem]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119065116_ReceberComprasMateriasPrimas'
)
BEGIN
    CREATE INDEX [IX_EntradasRecebimentoCompra_LinhaId] ON [EntradasRecebimentoCompra] ([LinhaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119065116_ReceberComprasMateriasPrimas'
)
BEGIN
    CREATE UNIQUE INDEX [IX_EntradasRecebimentoCompra_MovimentoId] ON [EntradasRecebimentoCompra] ([MovimentoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119065116_ReceberComprasMateriasPrimas'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119065116_ReceberComprasMateriasPrimas', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119072528_CadastrarReceitasProducao'
)
BEGIN
    CREATE TABLE [ReceitasProducao] (
        [Id] uniqueidentifier NOT NULL,
        [ProdutoVarianteId] uniqueidentifier NOT NULL,
        [Nome] nvarchar(120) NOT NULL,
        [Ativa] bit NOT NULL,
        [Token] uniqueidentifier NOT NULL,
        [CriadaPorId] uniqueidentifier NOT NULL,
        [CriadaEmUtc] datetimeoffset NOT NULL,
        [AtualizadaPorId] uniqueidentifier NOT NULL,
        [AtualizadaEmUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_ReceitasProducao] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ReceitasProducao_ProdutoVariantes_ProdutoVarianteId] FOREIGN KEY ([ProdutoVarianteId]) REFERENCES [ProdutoVariantes] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119072528_CadastrarReceitasProducao'
)
BEGIN
    CREATE TABLE [ReceitasProducaoVersoes] (
        [Id] uniqueidentifier NOT NULL,
        [Numero] int NOT NULL,
        [Rendimento] int NOT NULL,
        [CriadaPorId] uniqueidentifier NOT NULL,
        [CriadaEmUtc] datetimeoffset NOT NULL,
        [ReceitaId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ReceitasProducaoVersoes] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ReceitasProducaoVersoes_Positiva] CHECK ([Numero] > 0 AND [Rendimento] > 0),
        CONSTRAINT [FK_ReceitasProducaoVersoes_ReceitasProducao_ReceitaId] FOREIGN KEY ([ReceitaId]) REFERENCES [ReceitasProducao] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119072528_CadastrarReceitasProducao'
)
BEGIN
    CREATE TABLE [ItensReceitaProducao] (
        [Id] uniqueidentifier NOT NULL,
        [InsumoId] uniqueidentifier NOT NULL,
        [NomeInsumo] nvarchar(200) NOT NULL,
        [UnidadeBase] nvarchar(20) NOT NULL,
        [Quantidade] decimal(18,6) NOT NULL,
        [VersaoId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ItensReceitaProducao] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ItensReceitaProducao_Quantidade] CHECK ([Quantidade] > 0 AND ([UnidadeBase] IN ('Grama','Mililitro') OR ([UnidadeBase] = 'Unidade' AND [Quantidade] = FLOOR([Quantidade])))),
        CONSTRAINT [FK_ItensReceitaProducao_InsumosEstoque_InsumoId] FOREIGN KEY ([InsumoId]) REFERENCES [InsumosEstoque] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ItensReceitaProducao_ReceitasProducaoVersoes_VersaoId] FOREIGN KEY ([VersaoId]) REFERENCES [ReceitasProducaoVersoes] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119072528_CadastrarReceitasProducao'
)
BEGIN
    CREATE INDEX [IX_ItensReceitaProducao_InsumoId] ON [ItensReceitaProducao] ([InsumoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119072528_CadastrarReceitasProducao'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ItensReceitaProducao_VersaoId_InsumoId] ON [ItensReceitaProducao] ([VersaoId], [InsumoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119072528_CadastrarReceitasProducao'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_ReceitasProducao_VarianteAtiva] ON [ReceitasProducao] ([ProdutoVarianteId]) WHERE [Ativa] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119072528_CadastrarReceitasProducao'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ReceitasProducaoVersoes_ReceitaId_Numero] ON [ReceitasProducaoVersoes] ([ReceitaId], [Numero]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119072528_CadastrarReceitasProducao'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119072528_CadastrarReceitasProducao', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119074140_ReservarMateriasPrimasProducao'
)
BEGIN
    CREATE TABLE [OrdensProducao] (
        [Id] uniqueidentifier NOT NULL,
        [ProdutoVarianteId] uniqueidentifier NOT NULL,
        [ReceitaVersaoId] uniqueidentifier NOT NULL,
        [QuantidadePlanejada] int NOT NULL,
        [Situacao] nvarchar(20) NOT NULL,
        [IniciadaPorId] uniqueidentifier NOT NULL,
        [IniciadaEmUtc] datetimeoffset NOT NULL,
        [EncerradaPorId] uniqueidentifier NULL,
        [EncerradaEmUtc] datetimeoffset NULL,
        CONSTRAINT [PK_OrdensProducao] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_OrdensProducao_Valida] CHECK ([QuantidadePlanejada] > 0 AND (([Situacao] = 'EmAndamento' AND [EncerradaEmUtc] IS NULL AND [EncerradaPorId] IS NULL) OR ([Situacao] IN ('Concluida', 'Cancelada') AND [EncerradaEmUtc] IS NOT NULL AND [EncerradaPorId] IS NOT NULL))),
        CONSTRAINT [FK_OrdensProducao_ProdutoVariantes_ProdutoVarianteId] FOREIGN KEY ([ProdutoVarianteId]) REFERENCES [ProdutoVariantes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OrdensProducao_ReceitasProducaoVersoes_ReceitaVersaoId] FOREIGN KEY ([ReceitaVersaoId]) REFERENCES [ReceitasProducaoVersoes] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119074140_ReservarMateriasPrimasProducao'
)
BEGIN
    CREATE TABLE [NecessidadesOrdemProducao] (
        [Id] uniqueidentifier NOT NULL,
        [OrdemId] uniqueidentifier NOT NULL,
        [InsumoId] uniqueidentifier NOT NULL,
        [NomeInsumo] nvarchar(200) NOT NULL,
        [UnidadeBase] nvarchar(20) NOT NULL,
        [Quantidade] decimal(18,6) NOT NULL,
        CONSTRAINT [PK_NecessidadesOrdemProducao] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_NecessidadesOrdemProducao_Quantidade] CHECK ([Quantidade] > 0 AND ([UnidadeBase] IN ('Grama','Mililitro') OR ([UnidadeBase] = 'Unidade' AND [Quantidade] = FLOOR([Quantidade])))),
        CONSTRAINT [FK_NecessidadesOrdemProducao_InsumosEstoque_InsumoId] FOREIGN KEY ([InsumoId]) REFERENCES [InsumosEstoque] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_NecessidadesOrdemProducao_OrdensProducao_OrdemId] FOREIGN KEY ([OrdemId]) REFERENCES [OrdensProducao] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119074140_ReservarMateriasPrimasProducao'
)
BEGIN
    CREATE TABLE [AlocacoesMateriasPrimas] (
        [NecessidadeId] uniqueidentifier NOT NULL,
        [SaldoId] uniqueidentifier NOT NULL,
        [Reservada] decimal(18,6) NOT NULL,
        [Consumida] decimal(18,6) NOT NULL,
        CONSTRAINT [PK_AlocacoesMateriasPrimas] PRIMARY KEY ([NecessidadeId], [SaldoId]),
        CONSTRAINT [CK_AlocacoesMateriasPrimas_Quantidade] CHECK ([Reservada] > 0 AND [Consumida] >= 0 AND [Consumida] <= [Reservada]),
        CONSTRAINT [FK_AlocacoesMateriasPrimas_NecessidadesOrdemProducao_NecessidadeId] FOREIGN KEY ([NecessidadeId]) REFERENCES [NecessidadesOrdemProducao] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AlocacoesMateriasPrimas_SaldosInsumo_SaldoId] FOREIGN KEY ([SaldoId]) REFERENCES [SaldosInsumo] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119074140_ReservarMateriasPrimasProducao'
)
BEGIN
    CREATE INDEX [IX_AlocacoesMateriasPrimas_SaldoId] ON [AlocacoesMateriasPrimas] ([SaldoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119074140_ReservarMateriasPrimasProducao'
)
BEGIN
    CREATE INDEX [IX_NecessidadesOrdemProducao_InsumoId] ON [NecessidadesOrdemProducao] ([InsumoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119074140_ReservarMateriasPrimasProducao'
)
BEGIN
    CREATE UNIQUE INDEX [IX_NecessidadesOrdemProducao_OrdemId_InsumoId] ON [NecessidadesOrdemProducao] ([OrdemId], [InsumoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119074140_ReservarMateriasPrimasProducao'
)
BEGIN
    CREATE INDEX [IX_OrdensProducao_ProdutoVarianteId] ON [OrdensProducao] ([ProdutoVarianteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119074140_ReservarMateriasPrimasProducao'
)
BEGIN
    CREATE INDEX [IX_OrdensProducao_ReceitaVersaoId] ON [OrdensProducao] ([ReceitaVersaoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119074140_ReservarMateriasPrimasProducao'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119074140_ReservarMateriasPrimasProducao', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119075350_RegistrarOperacoesOrdensProducao'
)
BEGIN
    ALTER TABLE [OrdensProducao] ADD [ChaveCancelamento] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119075350_RegistrarOperacoesOrdensProducao'
)
BEGIN
    ALTER TABLE [OrdensProducao] ADD [ChaveInicio] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119075350_RegistrarOperacoesOrdensProducao'
)
BEGIN
    ALTER TABLE [OrdensProducao] ADD [ImpressaoInicio] nchar(64) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119075350_RegistrarOperacoesOrdensProducao'
)
BEGIN
    ALTER TABLE [OrdensProducao] ADD [NomeReceita] nvarchar(120) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119075350_RegistrarOperacoesOrdensProducao'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_OrdensProducao_EncerradaPorId_ChaveCancelamento] ON [OrdensProducao] ([EncerradaPorId], [ChaveCancelamento]) WHERE [EncerradaPorId] IS NOT NULL AND [ChaveCancelamento] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119075350_RegistrarOperacoesOrdensProducao'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_OrdensProducao_IniciadaPorId_ChaveInicio] ON [OrdensProducao] ([IniciadaPorId], [ChaveInicio]) WHERE [ChaveInicio] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119075350_RegistrarOperacoesOrdensProducao'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119075350_RegistrarOperacoesOrdensProducao', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119081003_ConcluirOrdensProducao'
)
BEGIN
    ALTER TABLE [OrdensProducao] ADD [ChaveConclusao] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119081003_ConcluirOrdensProducao'
)
BEGIN
    ALTER TABLE [OrdensProducao] ADD [ImpressaoConclusao] nchar(64) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119081003_ConcluirOrdensProducao'
)
BEGIN
    ALTER TABLE [OrdensProducao] ADD [MovimentoAcabadoId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119081003_ConcluirOrdensProducao'
)
BEGIN
    ALTER TABLE [OrdensProducao] ADD [QuantidadeProduzida] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119081003_ConcluirOrdensProducao'
)
BEGIN
    ALTER TABLE [OrdensProducao] ADD [Versao] uniqueidentifier NOT NULL DEFAULT (NEWID());
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119081003_ConcluirOrdensProducao'
)
BEGIN
    ALTER TABLE [AlocacoesMateriasPrimas] ADD [MovimentoConsumoId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119081003_ConcluirOrdensProducao'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_OrdensProducao_EncerradaPorId_ChaveConclusao] ON [OrdensProducao] ([EncerradaPorId], [ChaveConclusao]) WHERE [EncerradaPorId] IS NOT NULL AND [ChaveConclusao] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119081003_ConcluirOrdensProducao'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_OrdensProducao_MovimentoAcabadoId] ON [OrdensProducao] ([MovimentoAcabadoId]) WHERE [MovimentoAcabadoId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119081003_ConcluirOrdensProducao'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_AlocacoesMateriasPrimas_MovimentoConsumoId] ON [AlocacoesMateriasPrimas] ([MovimentoConsumoId]) WHERE [MovimentoConsumoId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119081003_ConcluirOrdensProducao'
)
BEGIN
    ALTER TABLE [AlocacoesMateriasPrimas] ADD CONSTRAINT [FK_AlocacoesMateriasPrimas_MovimentosInsumo_MovimentoConsumoId] FOREIGN KEY ([MovimentoConsumoId]) REFERENCES [MovimentosInsumo] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119081003_ConcluirOrdensProducao'
)
BEGIN
    ALTER TABLE [OrdensProducao] ADD CONSTRAINT [FK_OrdensProducao_MovimentosProdutoAcabado_MovimentoAcabadoId] FOREIGN KEY ([MovimentoAcabadoId]) REFERENCES [MovimentosProdutoAcabado] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119081003_ConcluirOrdensProducao'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119081003_ConcluirOrdensProducao', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119213711_PreservarNomesOrdensProducao'
)
BEGIN
    ALTER TABLE [OrdensProducao] ADD [NomeProduto] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119213711_PreservarNomesOrdensProducao'
)
BEGIN
    ALTER TABLE [OrdensProducao] ADD [NomeVariante] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119213711_PreservarNomesOrdensProducao'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119213711_PreservarNomesOrdensProducao', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120123635_RegistrarVendasExternas'
)
BEGIN
    CREATE TABLE [VendasExternas] (
        [Id] uniqueidentifier NOT NULL,
        [Canal] nvarchar(12) NOT NULL,
        [DescricaoCanal] nvarchar(100) NULL,
        [DataVenda] date NOT NULL,
        [Comprador] nvarchar(160) NULL,
        [Vencimento] date NULL,
        [TotalCentavos] bigint NOT NULL,
        [Situacao] nvarchar(12) NOT NULL,
        [ResponsavelId] uniqueidentifier NOT NULL,
        [CriadaEmUtc] datetimeoffset NOT NULL,
        [Versao] uniqueidentifier NOT NULL,
        [CanceladaPorId] uniqueidentifier NULL,
        [CanceladaEmUtc] datetimeoffset NULL,
        [MotivoCancelamento] nvarchar(500) NULL,
        CONSTRAINT [PK_VendasExternas] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_VendasExternas_Total] CHECK ([TotalCentavos] > 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120123635_RegistrarVendasExternas'
)
BEGIN
    CREATE TABLE [ItensVendaExterna] (
        [Id] uniqueidentifier NOT NULL,
        [ProdutoId] uniqueidentifier NOT NULL,
        [VarianteId] uniqueidentifier NOT NULL,
        [NomeProduto] nvarchar(200) NOT NULL,
        [NomeVariante] nvarchar(100) NOT NULL,
        [Quantidade] int NOT NULL,
        [PrecoUnitarioCentavos] bigint NOT NULL,
        [DescontoCentavos] bigint NOT NULL,
        [SubtotalCentavos] bigint NOT NULL,
        [VendaId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ItensVendaExterna] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ItensVendaExterna_Valores] CHECK ([Quantidade] > 0 AND [PrecoUnitarioCentavos] >= 0 AND [DescontoCentavos] >= 0 AND [SubtotalCentavos] >= 0),
        CONSTRAINT [FK_ItensVendaExterna_ProdutoVariantes_VarianteId] FOREIGN KEY ([VarianteId]) REFERENCES [ProdutoVariantes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ItensVendaExterna_Produtos_ProdutoId] FOREIGN KEY ([ProdutoId]) REFERENCES [Produtos] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ItensVendaExterna_VendasExternas_VendaId] FOREIGN KEY ([VendaId]) REFERENCES [VendasExternas] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120123635_RegistrarVendasExternas'
)
BEGIN
    CREATE TABLE [OperacoesVendaExterna] (
        [ResponsavelId] uniqueidentifier NOT NULL,
        [Chave] uniqueidentifier NOT NULL,
        [VendaId] uniqueidentifier NOT NULL,
        [Tipo] nvarchar(12) NOT NULL,
        [Fingerprint] nchar(64) NOT NULL,
        [Resultado] nvarchar(1024) NOT NULL,
        CONSTRAINT [PK_OperacoesVendaExterna] PRIMARY KEY ([ResponsavelId], [Chave]),
        CONSTRAINT [FK_OperacoesVendaExterna_VendasExternas_VendaId] FOREIGN KEY ([VendaId]) REFERENCES [VendasExternas] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120123635_RegistrarVendasExternas'
)
BEGIN
    CREATE TABLE [RecebimentosVendaExterna] (
        [Id] uniqueidentifier NOT NULL,
        [VendaId] uniqueidentifier NOT NULL,
        [ValorCentavos] bigint NOT NULL,
        [Data] date NOT NULL,
        [Meio] nvarchar(12) NOT NULL,
        [ResponsavelId] uniqueidentifier NOT NULL,
        [Chave] uniqueidentifier NOT NULL,
        [RegistradoEmUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_RecebimentosVendaExterna] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_RecebimentosVendaExterna_Valor] CHECK ([ValorCentavos] > 0),
        CONSTRAINT [FK_RecebimentosVendaExterna_VendasExternas_VendaId] FOREIGN KEY ([VendaId]) REFERENCES [VendasExternas] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120123635_RegistrarVendasExternas'
)
BEGIN
    CREATE TABLE [BaixasVendaExterna] (
        [MovimentoId] uniqueidentifier NOT NULL,
        [ItemId] uniqueidentifier NOT NULL,
        [LoteId] uniqueidentifier NOT NULL,
        [Quantidade] int NOT NULL,
        [MovimentoCancelamentoId] uniqueidentifier NULL,
        CONSTRAINT [PK_BaixasVendaExterna] PRIMARY KEY ([MovimentoId]),
        CONSTRAINT [CK_BaixasVendaExterna_Quantidade] CHECK ([Quantidade] > 0),
        CONSTRAINT [FK_BaixasVendaExterna_ItensVendaExterna_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [ItensVendaExterna] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BaixasVendaExterna_LotesProdutoAcabado_LoteId] FOREIGN KEY ([LoteId]) REFERENCES [LotesProdutoAcabado] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BaixasVendaExterna_MovimentosProdutoAcabado_MovimentoCancelamentoId] FOREIGN KEY ([MovimentoCancelamentoId]) REFERENCES [MovimentosProdutoAcabado] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BaixasVendaExterna_MovimentosProdutoAcabado_MovimentoId] FOREIGN KEY ([MovimentoId]) REFERENCES [MovimentosProdutoAcabado] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120123635_RegistrarVendasExternas'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BaixasVendaExterna_ItemId_LoteId] ON [BaixasVendaExterna] ([ItemId], [LoteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120123635_RegistrarVendasExternas'
)
BEGIN
    CREATE INDEX [IX_BaixasVendaExterna_LoteId] ON [BaixasVendaExterna] ([LoteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120123635_RegistrarVendasExternas'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_BaixasVendaExterna_MovimentoCancelamentoId] ON [BaixasVendaExterna] ([MovimentoCancelamentoId]) WHERE [MovimentoCancelamentoId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120123635_RegistrarVendasExternas'
)
BEGIN
    CREATE INDEX [IX_ItensVendaExterna_ProdutoId] ON [ItensVendaExterna] ([ProdutoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120123635_RegistrarVendasExternas'
)
BEGIN
    CREATE INDEX [IX_ItensVendaExterna_VarianteId] ON [ItensVendaExterna] ([VarianteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120123635_RegistrarVendasExternas'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ItensVendaExterna_VendaId_VarianteId] ON [ItensVendaExterna] ([VendaId], [VarianteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120123635_RegistrarVendasExternas'
)
BEGIN
    CREATE INDEX [IX_OperacoesVendaExterna_VendaId] ON [OperacoesVendaExterna] ([VendaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120123635_RegistrarVendasExternas'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RecebimentosVendaExterna_ResponsavelId_Chave] ON [RecebimentosVendaExterna] ([ResponsavelId], [Chave]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120123635_RegistrarVendasExternas'
)
BEGIN
    CREATE INDEX [IX_RecebimentosVendaExterna_VendaId] ON [RecebimentosVendaExterna] ([VendaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120123635_RegistrarVendasExternas'
)
BEGIN
    CREATE INDEX [IX_VendasExternas_DataVenda_Id] ON [VendasExternas] ([DataVenda], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120123635_RegistrarVendasExternas'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261120123635_RegistrarVendasExternas', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120130859_CriarNucleoFinanceiro'
)
BEGIN
    CREATE TABLE [LancamentosFinanceiros] (
        [Id] uniqueidentifier NOT NULL,
        [Tipo] nvarchar(20) NOT NULL,
        [Categoria] nvarchar(80) NOT NULL,
        [Descricao] nvarchar(300) NOT NULL,
        [ValorCentavos] bigint NOT NULL,
        [Data] date NOT NULL,
        [Meio] nvarchar(20) NOT NULL,
        [ResponsavelId] uniqueidentifier NOT NULL,
        [CriadoEmUtc] datetimeoffset NOT NULL,
        [CanceladoPorId] uniqueidentifier NULL,
        [CanceladoEmUtc] datetimeoffset NULL,
        [MotivoCancelamento] nvarchar(500) NULL,
        CONSTRAINT [PK_LancamentosFinanceiros] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_LancamentosFinanceiros_Valor] CHECK ([ValorCentavos] > 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120130859_CriarNucleoFinanceiro'
)
BEGIN
    CREATE TABLE [OperacoesFinanceiras] (
        [ResponsavelId] uniqueidentifier NOT NULL,
        [Chave] uniqueidentifier NOT NULL,
        [Impressao] nchar(64) NOT NULL,
        [Resultado] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_OperacoesFinanceiras] PRIMARY KEY ([ResponsavelId], [Chave])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120130859_CriarNucleoFinanceiro'
)
BEGIN
    CREATE TABLE [PagamentosFornecedores] (
        [Id] uniqueidentifier NOT NULL,
        [CompraId] uniqueidentifier NOT NULL,
        [ValorCentavos] bigint NOT NULL,
        [Data] date NOT NULL,
        [Meio] nvarchar(20) NOT NULL,
        [Referencia] nvarchar(300) NULL,
        [ResponsavelId] uniqueidentifier NOT NULL,
        [CriadoEmUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_PagamentosFornecedores] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_PagamentosFornecedores_Valor] CHECK ([ValorCentavos] > 0),
        CONSTRAINT [FK_PagamentosFornecedores_ComprasMateriasPrimas_CompraId] FOREIGN KEY ([CompraId]) REFERENCES [ComprasMateriasPrimas] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120130859_CriarNucleoFinanceiro'
)
BEGIN
    CREATE INDEX [IX_LancamentosFinanceiros_Data_Id] ON [LancamentosFinanceiros] ([Data], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120130859_CriarNucleoFinanceiro'
)
BEGIN
    CREATE INDEX [IX_PagamentosFornecedores_CompraId_Data_Id] ON [PagamentosFornecedores] ([CompraId], [Data], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120130859_CriarNucleoFinanceiro'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261120130859_CriarNucleoFinanceiro', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120144816_CriarAgendaAdministrativa'
)
BEGIN
    CREATE TABLE [CompromissosAgenda] (
        [Id] uniqueidentifier NOT NULL,
        [Versao] uniqueidentifier NOT NULL,
        [Titulo] nvarchar(120) NOT NULL,
        [Descricao] nvarchar(2000) NULL,
        [Categoria] nvarchar(80) NULL,
        [Data] date NOT NULL,
        [HorarioInicial] time NULL,
        [HorarioFinal] time NULL,
        [CriadoPorId] uniqueidentifier NOT NULL,
        [AtualizadoPorId] uniqueidentifier NOT NULL,
        [CriadoEmUtc] datetimeoffset NOT NULL,
        [AtualizadoEmUtc] datetimeoffset NOT NULL,
        [ExcluidoEmUtc] datetimeoffset NULL,
        [ExcluidoPorId] uniqueidentifier NULL,
        CONSTRAINT [PK_CompromissosAgenda] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_CompromissosAgenda_Horarios] CHECK ([HorarioFinal] IS NULL OR ([HorarioInicial] IS NOT NULL AND [HorarioFinal] > [HorarioInicial]))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120144816_CriarAgendaAdministrativa'
)
BEGIN
    CREATE TABLE [OperacoesAgenda] (
        [ResponsavelId] uniqueidentifier NOT NULL,
        [Chave] uniqueidentifier NOT NULL,
        [Operacao] nvarchar(10) NOT NULL,
        [Impressao] nchar(64) NOT NULL,
        [Resultado] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_OperacoesAgenda] PRIMARY KEY ([ResponsavelId], [Chave])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120144816_CriarAgendaAdministrativa'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_CompromissosAgenda_Data_HorarioInicial_Id] ON [CompromissosAgenda] ([Data], [HorarioInicial], [Id]) WHERE [ExcluidoEmUtc] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120144816_CriarAgendaAdministrativa'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261120144816_CriarAgendaAdministrativa', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120192729_PermitirEstoqueSemValidade'
)
BEGIN
    ALTER TABLE [LotesProdutoAcabado] DROP CONSTRAINT [CK_LotesProdutoAcabado_ValidadeOrigem_Valid];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120192729_PermitirEstoqueSemValidade'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[LotesProdutoAcabado]') AND [c].[name] = N'DataValidade');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [LotesProdutoAcabado] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [LotesProdutoAcabado] ALTER COLUMN [DataValidade] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120192729_PermitirEstoqueSemValidade'
)
BEGIN
    EXEC(N'ALTER TABLE [LotesProdutoAcabado] ADD CONSTRAINT [CK_LotesProdutoAcabado_ValidadeOrigem_Valid] CHECK (([OrigemValidade] = 1 AND [DataValidade] IS NOT NULL AND [PrazoValidadeAplicadoDias] IS NOT NULL AND [PrazoValidadeAplicadoDias] >= 0) OR ([OrigemValidade] = 2 AND [PrazoValidadeAplicadoDias] IS NULL AND [DataValidade] IS NOT NULL) OR ([OrigemValidade] = 3 AND [PrazoValidadeAplicadoDias] IS NULL AND [DataValidade] IS NULL))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261120192729_PermitirEstoqueSemValidade'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261120192729_PermitirEstoqueSemValidade', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121005851_AdicionarPublicacaoTemaLoja'
)
BEGIN
    CREATE TABLE [ConfiguracoesTemaLoja] (
        [Id] int NOT NULL,
        [Chave] nvarchar(32) NOT NULL,
        [Revisao] int NOT NULL,
        [PublicadoEmUtc] datetimeoffset NOT NULL,
        [AdministradorId] uniqueidentifier NOT NULL,
        [UltimaChaveIdempotencia] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_ConfiguracoesTemaLoja] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ConfiguracoesTemaLoja_Unica] CHECK ([Id] = 1)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121005851_AdicionarPublicacaoTemaLoja'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261121005851_AdicionarPublicacaoTemaLoja', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121094657_CriarPromocoes'
)
BEGIN
    CREATE TABLE [OperacoesPromocao] (
        [AdministradorId] uniqueidentifier NOT NULL,
        [Chave] uniqueidentifier NOT NULL,
        [Impressao] nchar(64) NOT NULL,
        [Resultado] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_OperacoesPromocao] PRIMARY KEY ([AdministradorId], [Chave])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121094657_CriarPromocoes'
)
BEGIN
    CREATE TABLE [Promocoes] (
        [Id] uniqueidentifier NOT NULL,
        [ProdutoId] uniqueidentifier NOT NULL,
        [Tipo] nvarchar(20) NOT NULL,
        [Escopo] nvarchar(24) NOT NULL,
        [Valor] bigint NOT NULL,
        [InicioUtc] datetimeoffset NULL,
        [FimUtc] datetimeoffset NULL,
        [Ativa] bit NOT NULL,
        [CriadaPorId] uniqueidentifier NOT NULL,
        [CriadaEmUtc] datetimeoffset NOT NULL,
        [AlteradaPorId] uniqueidentifier NOT NULL,
        [AlteradaEmUtc] datetimeoffset NOT NULL,
        [Versao] int NOT NULL,
        CONSTRAINT [PK_Promocoes] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_Promocoes_Id_ProdutoId] UNIQUE ([Id], [ProdutoId]),
        CONSTRAINT [CK_Promocoes_Escopo] CHECK ([Escopo] IN ('TodasVariantes', 'VariantesSelecionadas')),
        CONSTRAINT [CK_Promocoes_Valor] CHECK ([Valor] > 0 AND ([Tipo] = 'PrecoFixo' OR ([Tipo] = 'Percentual' AND [Valor] < 10000))),
        CONSTRAINT [CK_Promocoes_Vigencia] CHECK ([InicioUtc] IS NULL OR [FimUtc] IS NULL OR [InicioUtc] < [FimUtc]),
        CONSTRAINT [FK_Promocoes_Produtos_ProdutoId] FOREIGN KEY ([ProdutoId]) REFERENCES [Produtos] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121094657_CriarPromocoes'
)
BEGIN
    CREATE TABLE [PromocoesVariantes] (
        [PromocaoId] uniqueidentifier NOT NULL,
        [VarianteId] uniqueidentifier NOT NULL,
        [ProdutoId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_PromocoesVariantes] PRIMARY KEY ([PromocaoId], [VarianteId]),
        CONSTRAINT [FK_PromocoesVariantes_ProdutoVariantes_ProdutoId_VarianteId] FOREIGN KEY ([ProdutoId], [VarianteId]) REFERENCES [ProdutoVariantes] ([ProdutoId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PromocoesVariantes_Promocoes_PromocaoId_ProdutoId] FOREIGN KEY ([PromocaoId], [ProdutoId]) REFERENCES [Promocoes] ([Id], [ProdutoId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121094657_CriarPromocoes'
)
BEGIN
    CREATE INDEX [IX_Promocoes_ProdutoId_Ativa] ON [Promocoes] ([ProdutoId], [Ativa]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121094657_CriarPromocoes'
)
BEGIN
    CREATE INDEX [IX_PromocoesVariantes_ProdutoId_VarianteId] ON [PromocoesVariantes] ([ProdutoId], [VarianteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121094657_CriarPromocoes'
)
BEGIN
    CREATE INDEX [IX_PromocoesVariantes_PromocaoId_ProdutoId] ON [PromocoesVariantes] ([PromocaoId], [ProdutoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121094657_CriarPromocoes'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261121094657_CriarPromocoes', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121101248_RegistrarPrecoAceitoPedido'
)
BEGIN
    ALTER TABLE [ItensPedido] ADD [PrecoAceitoCentavos] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121101248_RegistrarPrecoAceitoPedido'
)
BEGIN
    ALTER TABLE [ItensPedido] ADD [PrecoRegularCentavos] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121101248_RegistrarPrecoAceitoPedido'
)
BEGIN
    ALTER TABLE [ItensPedido] ADD [PromocaoId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121101248_RegistrarPrecoAceitoPedido'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261121101248_RegistrarPrecoAceitoPedido', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121145025_AdicionarLancamentosFinanceirosPendentes'
)
BEGIN
    ALTER TABLE [OperacoesFinanceiras] ADD [Operacao] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121145025_AdicionarLancamentosFinanceirosPendentes'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[LancamentosFinanceiros]') AND [c].[name] = N'Meio');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [LancamentosFinanceiros] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [LancamentosFinanceiros] ALTER COLUMN [Meio] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121145025_AdicionarLancamentosFinanceirosPendentes'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[LancamentosFinanceiros]') AND [c].[name] = N'Data');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [LancamentosFinanceiros] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [LancamentosFinanceiros] ALTER COLUMN [Data] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121145025_AdicionarLancamentosFinanceirosPendentes'
)
BEGIN
    ALTER TABLE [LancamentosFinanceiros] ADD [Contraparte] nvarchar(150) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121145025_AdicionarLancamentosFinanceirosPendentes'
)
BEGIN
    ALTER TABLE [LancamentosFinanceiros] ADD [Observacoes] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121145025_AdicionarLancamentosFinanceirosPendentes'
)
BEGIN
    ALTER TABLE [LancamentosFinanceiros] ADD [QuitadoEmUtc] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121145025_AdicionarLancamentosFinanceirosPendentes'
)
BEGIN
    ALTER TABLE [LancamentosFinanceiros] ADD [QuitadoPorId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121145025_AdicionarLancamentosFinanceirosPendentes'
)
BEGIN
    ALTER TABLE [LancamentosFinanceiros] ADD [Vencimento] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121145025_AdicionarLancamentosFinanceirosPendentes'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_LancamentosFinanceiros_Tipo_Vencimento_Id] ON [LancamentosFinanceiros] ([Tipo], [Vencimento], [Id]) WHERE [Data] IS NULL AND [CanceladoEmUtc] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121145025_AdicionarLancamentosFinanceirosPendentes'
)
BEGIN
    EXEC(N'ALTER TABLE [LancamentosFinanceiros] ADD CONSTRAINT [CK_LancamentosFinanceiros_Realizacao] CHECK (([Data] IS NULL AND [Meio] IS NULL AND [Vencimento] IS NOT NULL
        AND [QuitadoPorId] IS NULL AND [QuitadoEmUtc] IS NULL)
    OR ([Data] IS NOT NULL AND [Meio] IS NOT NULL
        AND (([Vencimento] IS NULL AND [QuitadoPorId] IS NULL AND [QuitadoEmUtc] IS NULL)
            OR ([Vencimento] IS NOT NULL AND [QuitadoPorId] IS NOT NULL AND [QuitadoEmUtc] IS NOT NULL
                AND [CanceladoEmUtc] IS NULL))))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121145025_AdicionarLancamentosFinanceirosPendentes'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261121145025_AdicionarLancamentosFinanceirosPendentes', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121231543_RegistrarComprovantesPix'
)
BEGIN
    CREATE TABLE [EnviosComprovantePix] (
        [Id] uniqueidentifier NOT NULL,
        [PedidoId] uniqueidentifier NOT NULL,
        [ClienteId] uniqueidentifier NOT NULL,
        [Chave] uniqueidentifier NOT NULL,
        [VersaoAnterior] uniqueidentifier NULL,
        [EnviadoEmUtc] datetimeoffset NOT NULL,
        [Tipo] nvarchar(20) NOT NULL,
        [TamanhoBytes] int NOT NULL,
        [Sha256] nchar(64) NOT NULL,
        CONSTRAINT [PK_EnviosComprovantePix] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_EnviosComprovantePix_Pedidos_PedidoId] FOREIGN KEY ([PedidoId]) REFERENCES [Pedidos] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121231543_RegistrarComprovantesPix'
)
BEGIN
    CREATE TABLE [ComprovantesPixAtivos] (
        [PedidoId] uniqueidentifier NOT NULL,
        [EnvioId] uniqueidentifier NOT NULL,
        [Bytes] varbinary(max) NOT NULL,
        CONSTRAINT [PK_ComprovantesPixAtivos] PRIMARY KEY ([PedidoId]),
        CONSTRAINT [FK_ComprovantesPixAtivos_EnviosComprovantePix_EnvioId] FOREIGN KEY ([EnvioId]) REFERENCES [EnviosComprovantePix] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ComprovantesPixAtivos_Pedidos_PedidoId] FOREIGN KEY ([PedidoId]) REFERENCES [Pedidos] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121231543_RegistrarComprovantesPix'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ComprovantesPixAtivos_EnvioId] ON [ComprovantesPixAtivos] ([EnvioId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121231543_RegistrarComprovantesPix'
)
BEGIN
    CREATE UNIQUE INDEX [IX_EnviosComprovantePix_ClienteId_Chave] ON [EnviosComprovantePix] ([ClienteId], [Chave]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121231543_RegistrarComprovantesPix'
)
BEGIN
    CREATE INDEX [IX_EnviosComprovantePix_PedidoId] ON [EnviosComprovantePix] ([PedidoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121231543_RegistrarComprovantesPix'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261121231543_RegistrarComprovantesPix', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122003648_ConfigurarAtendimentoLoja'
)
BEGIN
    CREATE TABLE [CidadesEntregaPropria] (
        [Id] uniqueidentifier NOT NULL,
        [CodigoIbge] nchar(7) NOT NULL,
        [Nome] nvarchar(100) NOT NULL,
        [Uf] nchar(2) NOT NULL,
        [TarifaCentavos] bigint NOT NULL,
        [Ativa] bit NOT NULL,
        [Revisao] int NOT NULL,
        [CriadoPor] uniqueidentifier NOT NULL,
        [CriadoEmUtc] datetimeoffset NOT NULL,
        [AlteradoPor] uniqueidentifier NOT NULL,
        [AlteradoEmUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_CidadesEntregaPropria] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_CidadesEntregaPropria_Tarifa] CHECK ([TarifaCentavos] >= 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122003648_ConfigurarAtendimentoLoja'
)
BEGIN
    CREATE TABLE [ConfiguracoesAtendimento] (
        [Id] int NOT NULL,
        [RetiradaHabilitada] bit NOT NULL,
        [EntregaPropriaHabilitada] bit NOT NULL,
        [EnderecoRetirada] nvarchar(300) NULL,
        [InstrucoesRetirada] nvarchar(600) NULL,
        [WhatsApp] nvarchar(16) NULL,
        [WhatsAppConfirmado] bit NOT NULL,
        [WhatsAppHabilitado] bit NOT NULL,
        [Revisao] int NOT NULL,
        [AdministradorId] uniqueidentifier NOT NULL,
        [AlteradoEmUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_ConfiguracoesAtendimento] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ConfiguracoesAtendimento_Modalidade] CHECK ([RetiradaHabilitada] = 1 OR [EntregaPropriaHabilitada] = 1),
        CONSTRAINT [CK_ConfiguracoesAtendimento_Unica] CHECK ([Id] = 1),
        CONSTRAINT [CK_ConfiguracoesAtendimento_WhatsApp] CHECK (([WhatsAppConfirmado] = 0 OR [WhatsApp] IS NOT NULL) AND ([WhatsAppHabilitado] = 0 OR [WhatsAppConfirmado] = 1))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122003648_ConfigurarAtendimentoLoja'
)
BEGIN
    CREATE TABLE [OperacoesAtendimento] (
        [Autor] uniqueidentifier NOT NULL,
        [Chave] uniqueidentifier NOT NULL,
        [Impressao] nchar(64) NOT NULL,
        [Operacao] nvarchar(24) NOT NULL,
        [CidadeId] uniqueidentifier NULL,
        [RegistradaEmUtc] datetimeoffset NOT NULL,
        [ResultadoJson] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_OperacoesAtendimento] PRIMARY KEY ([Autor], [Chave])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122003648_ConfigurarAtendimentoLoja'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CidadesEntregaPropria_CodigoIbge] ON [CidadesEntregaPropria] ([CodigoIbge]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122003648_ConfigurarAtendimentoLoja'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261122003648_ConfigurarAtendimentoLoja', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122020131_RegistrarEntregaCheckout'
)
BEGIN
    ALTER TABLE [Pedidos] DROP CONSTRAINT [CK_Pedidos_Modalidade_Valid];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122020131_RegistrarEntregaCheckout'
)
BEGIN
    ALTER TABLE [Pedidos] ADD [Entrega] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122020131_RegistrarEntregaCheckout'
)
BEGIN
    ALTER TABLE [Pedidos] ADD [FreteCentavos] bigint NOT NULL DEFAULT CAST(0 AS bigint);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122020131_RegistrarEntregaCheckout'
)
BEGIN
    ALTER TABLE [Pedidos] ADD [HashOfertaEntrega] varchar(64) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122020131_RegistrarEntregaCheckout'
)
BEGIN
    EXEC(N'ALTER TABLE [Pedidos] ADD [SubtotalProdutosCentavos] AS [TotalCentavos] - [FreteCentavos] PERSISTED');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122020131_RegistrarEntregaCheckout'
)
BEGIN
    EXEC(N'ALTER TABLE [Pedidos] ADD CONSTRAINT [CK_Pedidos_Frete_Valid] CHECK ([FreteCentavos] >= 0 AND [FreteCentavos] <= [TotalCentavos])');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122020131_RegistrarEntregaCheckout'
)
BEGIN
    EXEC(N'ALTER TABLE [Pedidos] ADD CONSTRAINT [CK_Pedidos_Modalidade_Valid] CHECK (([ModalidadeEntrega] = 1 AND [FreteCentavos] = 0) OR ([ModalidadeEntrega] = 2 AND [Entrega] IS NOT NULL))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122020131_RegistrarEntregaCheckout'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261122020131_RegistrarEntregaCheckout', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122235922_RegistrarCicloEntregaPropria'
)
BEGIN
    ALTER TABLE [Pedidos] DROP CONSTRAINT [CK_Pedidos_Auditoria_Valid];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122235922_RegistrarCicloEntregaPropria'
)
BEGIN
    ALTER TABLE [Pedidos] DROP CONSTRAINT [CK_Pedidos_Cronologia_Valid];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122235922_RegistrarCicloEntregaPropria'
)
BEGIN
    ALTER TABLE [Pedidos] DROP CONSTRAINT [CK_Pedidos_Situacao_Valid];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122235922_RegistrarCicloEntregaPropria'
)
BEGIN
    ALTER TABLE [Pedidos] ADD [SaidaEntregaEmUtc] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122235922_RegistrarCicloEntregaPropria'
)
BEGIN
    ALTER TABLE [Pedidos] ADD [SaidaEntregaPorId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122235922_RegistrarCicloEntregaPropria'
)
BEGIN
    CREATE TABLE [OperacoesEntregaPropria] (
        [AdministradorId] uniqueidentifier NOT NULL,
        [Chave] uniqueidentifier NOT NULL,
        [PedidoId] uniqueidentifier NOT NULL,
        [VersaoEsperada] binary(8) NOT NULL,
        [Etapa] smallint NOT NULL,
        [RealizadaEmUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_OperacoesEntregaPropria] PRIMARY KEY ([AdministradorId], [Chave]),
        CONSTRAINT [FK_OperacoesEntregaPropria_Pedidos_PedidoId] FOREIGN KEY ([PedidoId]) REFERENCES [Pedidos] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122235922_RegistrarCicloEntregaPropria'
)
BEGIN
    EXEC(N'ALTER TABLE [Pedidos] ADD CONSTRAINT [CK_Pedidos_Auditoria_Valid] CHECK (([PagamentoConfirmadoEmUtc] IS NULL AND [PagamentoConfirmadoPorId] IS NULL OR ([PagamentoConfirmadoEmUtc] IS NOT NULL AND [PagamentoConfirmadoPorId] IS NOT NULL AND [PagamentoConfirmadoPorId] <> ''00000000-0000-0000-0000-000000000000'' AND DATEPART(TZOFFSET, [PagamentoConfirmadoEmUtc]) = 0)) AND ([PreparacaoIniciadaEmUtc] IS NULL AND [PreparacaoIniciadaPorId] IS NULL OR ([PreparacaoIniciadaEmUtc] IS NOT NULL AND [PreparacaoIniciadaPorId] IS NOT NULL AND [PreparacaoIniciadaPorId] <> ''00000000-0000-0000-0000-000000000000'' AND DATEPART(TZOFFSET, [PreparacaoIniciadaEmUtc]) = 0)) AND ([RetiradaAutorizadaEmUtc] IS NULL AND [RetiradaAutorizadaPorId] IS NULL OR ([RetiradaAutorizadaEmUtc] IS NOT NULL AND [RetiradaAutorizadaPorId] IS NOT NULL AND [RetiradaAutorizadaPorId] <> ''00000000-0000-0000-0000-000000000000'' AND DATEPART(TZOFFSET, [RetiradaAutorizadaEmUtc]) = 0)) AND ([SaidaEntregaEmUtc] IS NULL AND [SaidaEntregaPorId] IS NULL OR ([SaidaEntregaEmUtc] IS NOT NULL AND [SaidaEntregaPorId] IS NOT NULL AND [SaidaEntregaPorId] <> ''00000000-0000-0000-0000-000000000000'' AND DATEPART(TZOFFSET, [SaidaEntregaEmUtc]) = 0)))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122235922_RegistrarCicloEntregaPropria'
)
BEGIN
    EXEC(N'ALTER TABLE [Pedidos] ADD CONSTRAINT [CK_Pedidos_Cronologia_Valid] CHECK (([PagamentoConfirmadoEmUtc] IS NULL OR ([PagamentoConfirmadoEmUtc] >= [CriadoEmUtc] AND [PagamentoConfirmadoEmUtc] < [PrazoPagamentoEmUtc])) AND ([PreparacaoIniciadaEmUtc] IS NULL OR ([PagamentoConfirmadoEmUtc] IS NOT NULL AND [PreparacaoIniciadaEmUtc] >= [PagamentoConfirmadoEmUtc])) AND ([RetiradaAutorizadaEmUtc] IS NULL OR ([PreparacaoIniciadaEmUtc] IS NOT NULL AND [RetiradaAutorizadaEmUtc] >= [PreparacaoIniciadaEmUtc])) AND ([EncerradoEmUtc] IS NULL OR (DATEPART(TZOFFSET, [EncerradoEmUtc]) = 0 AND [EncerradoEmUtc] >= COALESCE([SaidaEntregaEmUtc], [RetiradaAutorizadaEmUtc], [PreparacaoIniciadaEmUtc], [PagamentoConfirmadoEmUtc], [CriadoEmUtc]))))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122235922_RegistrarCicloEntregaPropria'
)
BEGIN
    EXEC(N'ALTER TABLE [Pedidos] ADD CONSTRAINT [CK_Pedidos_SaidaEntrega_Valid] CHECK (([SaidaEntregaEmUtc] IS NULL AND [Situacao] <> 8 AND ([Situacao] <> 5 OR [ModalidadeEntrega] = 1)) OR ([SaidaEntregaEmUtc] IS NOT NULL AND [ModalidadeEntrega] = 2 AND [Situacao] IN (5, 8) AND [RetiradaAutorizadaEmUtc] IS NULL AND [PreparacaoIniciadaEmUtc] IS NOT NULL AND [SaidaEntregaEmUtc] >= [PreparacaoIniciadaEmUtc]))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122235922_RegistrarCicloEntregaPropria'
)
BEGIN
    EXEC(N'ALTER TABLE [Pedidos] ADD CONSTRAINT [CK_Pedidos_Situacao_Valid] CHECK (([Situacao] = 1 AND [PagamentoConfirmadoEmUtc] IS NULL AND [EncerradoEmUtc] IS NULL) OR ([Situacao] = 2 AND [PagamentoConfirmadoEmUtc] IS NOT NULL AND [PreparacaoIniciadaEmUtc] IS NULL AND [EncerradoEmUtc] IS NULL) OR ([Situacao] = 3 AND [PreparacaoIniciadaEmUtc] IS NOT NULL AND [RetiradaAutorizadaEmUtc] IS NULL AND [EncerradoEmUtc] IS NULL) OR ([Situacao] = 4 AND [RetiradaAutorizadaEmUtc] IS NOT NULL AND [EncerradoEmUtc] IS NULL) OR ([Situacao] = 5 AND COALESCE([RetiradaAutorizadaEmUtc], [SaidaEntregaEmUtc]) IS NOT NULL AND [EncerradoEmUtc] IS NOT NULL) OR ([Situacao] = 8 AND [SaidaEntregaEmUtc] IS NOT NULL AND [EncerradoEmUtc] IS NULL) OR ([Situacao] = 6 AND [EncerradoEmUtc] IS NOT NULL AND ([PagamentoConfirmadoEmUtc] IS NOT NULL OR [EncerradoEmUtc] < [PrazoPagamentoEmUtc])) OR ([Situacao] = 7 AND [PagamentoConfirmadoEmUtc] IS NULL AND [EncerradoEmUtc] IS NOT NULL AND [EncerradoEmUtc] >= [PrazoPagamentoEmUtc]))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122235922_RegistrarCicloEntregaPropria'
)
BEGIN
    CREATE INDEX [IX_OperacoesEntregaPropria_PedidoId] ON [OperacoesEntregaPropria] ([PedidoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261122235922_RegistrarCicloEntregaPropria'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261122235922_RegistrarCicloEntregaPropria', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123003937_RegistrarCotacoesCorreiosManual'
)
BEGIN
    ALTER TABLE [ConfiguracoesAtendimento] ADD [CotacaoManualCorreiosHabilitada] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123003937_RegistrarCotacoesCorreiosManual'
)
BEGIN
    ALTER TABLE [ConfiguracoesAtendimento] ADD [ValidadePropostaCorreiosHoras] int NOT NULL DEFAULT 48;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123003937_RegistrarCotacoesCorreiosManual'
)
BEGIN
    CREATE TABLE [SolicitacoesCorreios] (
        [Id] uniqueidentifier NOT NULL,
        [ClienteId] uniqueidentifier NOT NULL,
        [CriadaEmUtc] datetimeoffset NOT NULL,
        [ItensJson] nvarchar(max) NOT NULL,
        [EnderecoJson] nvarchar(max) NOT NULL,
        [Impressao] varchar(64) NOT NULL,
        [Versao] int NOT NULL,
        [Situacao] smallint NOT NULL,
        [Revisao] int NULL,
        [RevisaoAceita] int NULL,
        [ValidaAteUtc] datetimeoffset NULL,
        CONSTRAINT [PK_SolicitacoesCorreios] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_SolicitacoesCorreios_Revisao] CHECK (([Revisao] IS NULL AND [ValidaAteUtc] IS NULL OR [Revisao] > 0 AND [ValidaAteUtc] IS NOT NULL) AND ([RevisaoAceita] IS NULL OR [RevisaoAceita] = [Revisao])),
        CONSTRAINT [CK_SolicitacoesCorreios_Situacao] CHECK ([Situacao] BETWEEN 1 AND 7 AND [Versao] > 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123003937_RegistrarCotacoesCorreiosManual'
)
BEGIN
    CREATE TABLE [OperacoesCotacoesCorreios] (
        [Autor] uniqueidentifier NOT NULL,
        [Admin] bit NOT NULL,
        [Chave] uniqueidentifier NOT NULL,
        [SolicitacaoId] uniqueidentifier NOT NULL,
        [Impressao] varchar(64) NOT NULL,
        [Acao] smallint NOT NULL,
        [ExecutadaEmUtc] datetimeoffset NOT NULL,
        [Motivo] nvarchar(300) NULL,
        [ResultadoJson] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_OperacoesCotacoesCorreios] PRIMARY KEY ([Autor], [Admin], [Chave]),
        CONSTRAINT [FK_OperacoesCotacoesCorreios_SolicitacoesCorreios_SolicitacaoId] FOREIGN KEY ([SolicitacaoId]) REFERENCES [SolicitacoesCorreios] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123003937_RegistrarCotacoesCorreiosManual'
)
BEGIN
    CREATE TABLE [PropostasCorreios] (
        [SolicitacaoId] uniqueidentifier NOT NULL,
        [Revisao] int NOT NULL,
        [Servico] nvarchar(60) NOT NULL,
        [FreteCentavos] bigint NOT NULL,
        [PrazoDias] int NOT NULL,
        [ValidaAteUtc] datetimeoffset NOT NULL,
        [PesoTotalGramas] int NULL,
        [VolumesJson] nvarchar(max) NOT NULL,
        [PublicadaEmUtc] datetimeoffset NOT NULL,
        [PublicadaPor] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_PropostasCorreios] PRIMARY KEY ([SolicitacaoId], [Revisao]),
        CONSTRAINT [CK_PropostasCorreios_Valores] CHECK ([Revisao] > 0 AND [FreteCentavos] >= 0 AND [PrazoDias] > 0 AND [ValidaAteUtc] > [PublicadaEmUtc]),
        CONSTRAINT [FK_PropostasCorreios_SolicitacoesCorreios_SolicitacaoId] FOREIGN KEY ([SolicitacaoId]) REFERENCES [SolicitacoesCorreios] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123003937_RegistrarCotacoesCorreiosManual'
)
BEGIN
    EXEC(N'ALTER TABLE [ConfiguracoesAtendimento] ADD CONSTRAINT [CK_ConfiguracoesAtendimento_ValidadePostal] CHECK ([ValidadePropostaCorreiosHoras] BETWEEN 1 AND 168)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123003937_RegistrarCotacoesCorreiosManual'
)
BEGIN
    CREATE INDEX [IX_OperacoesCotacoesCorreios_SolicitacaoId] ON [OperacoesCotacoesCorreios] ([SolicitacaoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123003937_RegistrarCotacoesCorreiosManual'
)
BEGIN
    CREATE INDEX [IX_SolicitacoesCorreios_ClienteId_CriadaEmUtc] ON [SolicitacoesCorreios] ([ClienteId], [CriadaEmUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123003937_RegistrarCotacoesCorreiosManual'
)
BEGIN
    CREATE INDEX [IX_SolicitacoesCorreios_Situacao_CriadaEmUtc] ON [SolicitacoesCorreios] ([Situacao], [CriadaEmUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123003937_RegistrarCotacoesCorreiosManual'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261123003937_RegistrarCotacoesCorreiosManual', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123005819_ConverterCotacaoCorreiosEmPedido'
)
BEGIN
    ALTER TABLE [Pedidos] DROP CONSTRAINT [CK_Pedidos_Modalidade_Valid];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123005819_ConverterCotacaoCorreiosEmPedido'
)
BEGIN
    ALTER TABLE [Pedidos] ADD [CotacaoCorreiosId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123005819_ConverterCotacaoCorreiosEmPedido'
)
BEGIN
    ALTER TABLE [Pedidos] ADD [RevisaoCotacaoCorreios] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123005819_ConverterCotacaoCorreiosEmPedido'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Pedidos_CotacaoCorreiosId] ON [Pedidos] ([CotacaoCorreiosId]) WHERE [CotacaoCorreiosId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123005819_ConverterCotacaoCorreiosEmPedido'
)
BEGIN
    CREATE INDEX [IX_Pedidos_CotacaoCorreiosId_RevisaoCotacaoCorreios] ON [Pedidos] ([CotacaoCorreiosId], [RevisaoCotacaoCorreios]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123005819_ConverterCotacaoCorreiosEmPedido'
)
BEGIN
    EXEC(N'ALTER TABLE [Pedidos] ADD CONSTRAINT [CK_Pedidos_Modalidade_Valid] CHECK (((([ModalidadeEntrega] = 1 AND [FreteCentavos] = 0) OR ([ModalidadeEntrega] = 2 AND [Entrega] IS NOT NULL)) AND [CotacaoCorreiosId] IS NULL AND [RevisaoCotacaoCorreios] IS NULL) OR ([ModalidadeEntrega] = 3 AND [Entrega] IS NOT NULL AND [CotacaoCorreiosId] IS NOT NULL AND [RevisaoCotacaoCorreios] IS NOT NULL AND [RevisaoCotacaoCorreios] > 0 AND [RetiradaAutorizadaEmUtc] IS NULL AND [Situacao] NOT IN (4, 5, 8)))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123005819_ConverterCotacaoCorreiosEmPedido'
)
BEGIN
    ALTER TABLE [Pedidos] ADD CONSTRAINT [FK_Pedidos_PropostasCorreios_CotacaoCorreiosId_RevisaoCotacaoCorreios] FOREIGN KEY ([CotacaoCorreiosId], [RevisaoCotacaoCorreios]) REFERENCES [PropostasCorreios] ([SolicitacaoId], [Revisao]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123005819_ConverterCotacaoCorreiosEmPedido'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261123005819_ConverterCotacaoCorreiosEmPedido', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123011231_RegistrarPostagemPostal'
)
BEGIN
    ALTER TABLE [Pedidos] DROP CONSTRAINT [CK_Pedidos_Modalidade_Valid];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123011231_RegistrarPostagemPostal'
)
BEGIN
    ALTER TABLE [Pedidos] DROP CONSTRAINT [CK_Pedidos_SaidaEntrega_Valid];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123011231_RegistrarPostagemPostal'
)
BEGIN
    ALTER TABLE [Pedidos] DROP CONSTRAINT [CK_Pedidos_Situacao_Valid];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123011231_RegistrarPostagemPostal'
)
BEGIN
    ALTER TABLE [Pedidos] ADD [CodigoRastreamento] varchar(13) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123011231_RegistrarPostagemPostal'
)
BEGIN
    ALTER TABLE [Pedidos] ADD [ServicoPostalUtilizado] nvarchar(60) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123011231_RegistrarPostagemPostal'
)
BEGIN
    CREATE TABLE [OperacoesEntregaPostal] (
        [AdministradorId] uniqueidentifier NOT NULL,
        [Chave] uniqueidentifier NOT NULL,
        [PedidoId] uniqueidentifier NOT NULL,
        [Impressao] varchar(64) NOT NULL,
        [Etapa] smallint NOT NULL,
        [RealizadaEmUtc] datetimeoffset NOT NULL,
        [Resultado] smallint NOT NULL,
        [CodigoAnterior] varchar(13) NULL,
        [CodigoNovo] varchar(13) NULL,
        CONSTRAINT [PK_OperacoesEntregaPostal] PRIMARY KEY ([AdministradorId], [Chave]),
        CONSTRAINT [FK_OperacoesEntregaPostal_Pedidos_PedidoId] FOREIGN KEY ([PedidoId]) REFERENCES [Pedidos] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123011231_RegistrarPostagemPostal'
)
BEGIN
    EXEC(N'ALTER TABLE [Pedidos] ADD CONSTRAINT [CK_Pedidos_Modalidade_Valid] CHECK (((([ModalidadeEntrega] = 1 AND [FreteCentavos] = 0) OR ([ModalidadeEntrega] = 2 AND [Entrega] IS NOT NULL)) AND [CotacaoCorreiosId] IS NULL AND [RevisaoCotacaoCorreios] IS NULL) OR ([ModalidadeEntrega] = 3 AND [Entrega] IS NOT NULL AND [CotacaoCorreiosId] IS NOT NULL AND [RevisaoCotacaoCorreios] IS NOT NULL AND [RevisaoCotacaoCorreios] > 0 AND [RetiradaAutorizadaEmUtc] IS NULL AND [Situacao] NOT IN (4, 8)))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123011231_RegistrarPostagemPostal'
)
BEGIN
    EXEC(N'ALTER TABLE [Pedidos] ADD CONSTRAINT [CK_Pedidos_Postagem_Valid] CHECK ((([ModalidadeEntrega] <> 3 OR [SaidaEntregaEmUtc] IS NULL) AND [ServicoPostalUtilizado] IS NULL AND [CodigoRastreamento] IS NULL) OR ([ModalidadeEntrega] = 3 AND [SaidaEntregaEmUtc] IS NOT NULL AND [ServicoPostalUtilizado] IS NOT NULL AND LEN(LTRIM(RTRIM([ServicoPostalUtilizado]))) > 0 AND ([CodigoRastreamento] IS NULL OR LEN([CodigoRastreamento]) = 13)))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123011231_RegistrarPostagemPostal'
)
BEGIN
    EXEC(N'ALTER TABLE [Pedidos] ADD CONSTRAINT [CK_Pedidos_SaidaEntrega_Valid] CHECK (([SaidaEntregaEmUtc] IS NULL AND [Situacao] NOT IN (8, 9) AND ([Situacao] <> 5 OR [ModalidadeEntrega] = 1)) OR ([SaidaEntregaEmUtc] IS NOT NULL AND (([ModalidadeEntrega] = 2 AND [Situacao] IN (5, 8)) OR ([ModalidadeEntrega] = 3 AND [Situacao] IN (5, 9))) AND [RetiradaAutorizadaEmUtc] IS NULL AND [PreparacaoIniciadaEmUtc] IS NOT NULL AND [SaidaEntregaEmUtc] >= [PreparacaoIniciadaEmUtc]))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123011231_RegistrarPostagemPostal'
)
BEGIN
    EXEC(N'ALTER TABLE [Pedidos] ADD CONSTRAINT [CK_Pedidos_Situacao_Valid] CHECK (([Situacao] = 1 AND [PagamentoConfirmadoEmUtc] IS NULL AND [EncerradoEmUtc] IS NULL) OR ([Situacao] = 2 AND [PagamentoConfirmadoEmUtc] IS NOT NULL AND [PreparacaoIniciadaEmUtc] IS NULL AND [EncerradoEmUtc] IS NULL) OR ([Situacao] = 3 AND [PreparacaoIniciadaEmUtc] IS NOT NULL AND [RetiradaAutorizadaEmUtc] IS NULL AND [EncerradoEmUtc] IS NULL) OR ([Situacao] = 4 AND [RetiradaAutorizadaEmUtc] IS NOT NULL AND [EncerradoEmUtc] IS NULL) OR ([Situacao] = 5 AND COALESCE([RetiradaAutorizadaEmUtc], [SaidaEntregaEmUtc]) IS NOT NULL AND [EncerradoEmUtc] IS NOT NULL) OR ([Situacao] IN (8, 9) AND [SaidaEntregaEmUtc] IS NOT NULL AND [EncerradoEmUtc] IS NULL) OR ([Situacao] = 6 AND [EncerradoEmUtc] IS NOT NULL AND ([PagamentoConfirmadoEmUtc] IS NOT NULL OR [EncerradoEmUtc] < [PrazoPagamentoEmUtc])) OR ([Situacao] = 7 AND [PagamentoConfirmadoEmUtc] IS NULL AND [EncerradoEmUtc] IS NOT NULL AND [EncerradoEmUtc] >= [PrazoPagamentoEmUtc]))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123011231_RegistrarPostagemPostal'
)
BEGIN
    CREATE INDEX [IX_OperacoesEntregaPostal_PedidoId] ON [OperacoesEntregaPostal] ([PedidoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123011231_RegistrarPostagemPostal'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261123011231_RegistrarPostagemPostal', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123200209_AdicionarNumeroPublicoPedido'
)
BEGIN
    ALTER TABLE [Pedidos] ADD [NumeroPublico] varchar(13) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123200209_AdicionarNumeroPublicoPedido'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Pedidos_BackfillNumeroPublico] ON [Pedidos] ([NumeroPublico]) WHERE [NumeroPublico] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123200209_AdicionarNumeroPublicoPedido'
)
BEGIN
    EXEC(N'
    DECLARE @id uniqueidentifier, @codigo varchar(13), @bytes varbinary(10),
        @pos int, @tentativas int, @indice int, @tamanho int, @limite int,
        @alfabeto varchar(32) = ''23456789ACDEFHJKMNPQRTUVWXY'';
    SET @tamanho = LEN(@alfabeto);
    SET @limite = 256 - (256 % @tamanho);

    DECLARE pedidos_historicos CURSOR LOCAL STATIC READ_ONLY FOR
        SELECT [Id] FROM [Pedidos] WHERE [NumeroPublico] IS NULL;
    OPEN pedidos_historicos;
    FETCH NEXT FROM pedidos_historicos INTO @id;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @tentativas = 0;
        WHILE 1 = 1
        BEGIN
            SET @tentativas += 1;
            IF @tentativas > 20
                THROW 51000, ''Falha ao atribuir numero publico de pedido.'', 1;

            SET @bytes = CRYPT_GEN_RANDOM(10);
            SET @codigo = ''XQ-'';
            SET @pos = 1;
            WHILE @pos <= 10
            BEGIN
                SET @indice = CONVERT(int, SUBSTRING(@bytes, @pos, 1));
                WHILE @indice >= @limite
                    SET @indice = CONVERT(int, CRYPT_GEN_RANDOM(1));
                SET @codigo += SUBSTRING(@alfabeto, (@indice % @tamanho) + 1, 1);
                SET @pos += 1;
            END;

            IF NOT EXISTS (SELECT 1 FROM [Pedidos] WHERE [NumeroPublico] = @codigo)
            BEGIN
                UPDATE [Pedidos] SET [NumeroPublico] = @codigo WHERE [Id] = @id;
                BREAK;
            END;
        END;
        FETCH NEXT FROM pedidos_historicos INTO @id;
    END;

    CLOSE pedidos_historicos;
    DEALLOCATE pedidos_historicos;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123200209_AdicionarNumeroPublicoPedido'
)
BEGIN
    DROP INDEX [IX_Pedidos_BackfillNumeroPublico] ON [Pedidos];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123200209_AdicionarNumeroPublicoPedido'
)
BEGIN
    DECLARE @var3 nvarchar(max);
    SELECT @var3 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Pedidos]') AND [c].[name] = N'NumeroPublico');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [Pedidos] DROP CONSTRAINT ' + @var3 + ';');
    ALTER TABLE [Pedidos] ALTER COLUMN [NumeroPublico] varchar(13) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123200209_AdicionarNumeroPublicoPedido'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Pedidos_NumeroPublico] ON [Pedidos] ([NumeroPublico]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123200209_AdicionarNumeroPublicoPedido'
)
BEGIN
    EXEC(N'ALTER TABLE [Pedidos] ADD CONSTRAINT [CK_Pedidos_NumeroPublico_Formato] CHECK (LEN([NumeroPublico]) = 13 AND LEFT([NumeroPublico], 3) COLLATE Latin1_General_100_BIN2 = ''XQ-'' AND SUBSTRING([NumeroPublico], 4, 10) COLLATE Latin1_General_100_BIN2 NOT LIKE ''%[^23456789ACDEFHJKMNPQRTUVWXY]%'')');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123200209_AdicionarNumeroPublicoPedido'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261123200209_AdicionarNumeroPublicoPedido', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123202620_CriarPromocoesFrete'
)
BEGIN
    CREATE TABLE [PromocoesFrete] (
        [Id] uniqueidentifier NOT NULL,
        [Nome] nvarchar(120) NOT NULL,
        [Tipo] int NOT NULL,
        [Valor] bigint NOT NULL,
        [Modalidades] int NOT NULL,
        [SubtotalMinimoCentavos] bigint NOT NULL,
        [InicioUtc] datetimeoffset NULL,
        [FimUtc] datetimeoffset NULL,
        [Ativa] bit NOT NULL,
        [Versao] int NOT NULL,
        [CriadaPorId] uniqueidentifier NOT NULL,
        [CriadaEmUtc] datetimeoffset NOT NULL,
        [AlteradaPorId] uniqueidentifier NOT NULL,
        [AlteradaEmUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_PromocoesFrete] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_PromocoesFrete_Modalidades] CHECK ([Modalidades] IN (1, 2, 3)),
        CONSTRAINT [CK_PromocoesFrete_NomeVersao] CHECK (LEN(LTRIM(RTRIM([Nome]))) > 0 AND [Versao] > 0),
        CONSTRAINT [CK_PromocoesFrete_Valores] CHECK ([SubtotalMinimoCentavos] >= 0 AND (([Tipo] = 1 AND [Valor] BETWEEN 1 AND 10000) OR ([Tipo] = 2 AND [Valor] > 0) OR ([Tipo] = 3 AND [Valor] = 0))),
        CONSTRAINT [CK_PromocoesFrete_Vigencia] CHECK (([InicioUtc] IS NULL OR DATEPART(TZOFFSET, [InicioUtc]) = 0) AND ([FimUtc] IS NULL OR DATEPART(TZOFFSET, [FimUtc]) = 0) AND ([InicioUtc] IS NULL OR [FimUtc] IS NULL OR [InicioUtc] < [FimUtc]))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123202620_CriarPromocoesFrete'
)
BEGIN
    CREATE INDEX [IX_PromocoesFrete_Ativa_FimUtc] ON [PromocoesFrete] ([Ativa], [FimUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123202620_CriarPromocoesFrete'
)
BEGIN
    CREATE INDEX [IX_PromocoesFrete_CriadaEmUtc_Id] ON [PromocoesFrete] ([CriadaEmUtc] DESC, [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123202620_CriarPromocoesFrete'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261123202620_CriarPromocoesFrete', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123225109_CongelarDescontoFretePostal'
)
BEGIN
    ALTER TABLE [PropostasCorreios] ADD [DescontoFrete] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123225109_CongelarDescontoFretePostal'
)
BEGIN
    ALTER TABLE [PropostasCorreios] ADD [SubtotalProdutosCentavos] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123225109_CongelarDescontoFretePostal'
)
BEGIN
    EXEC(N'ALTER TABLE [PropostasCorreios] ADD CONSTRAINT [CK_PropostasCorreios_Subtotal] CHECK (([SubtotalProdutosCentavos] IS NULL AND [DescontoFrete] IS NULL) OR ([SubtotalProdutosCentavos] IS NOT NULL AND [SubtotalProdutosCentavos] >= 0 AND [SubtotalProdutosCentavos] <= 9223372036854775807 - [FreteCentavos]))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123225109_CongelarDescontoFretePostal'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261123225109_CongelarDescontoFretePostal', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123234034_VersionarEExcluirCategorias'
)
BEGIN
    ALTER TABLE [Categorias] ADD [Versao] uniqueidentifier NOT NULL DEFAULT (NEWID());
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123234034_VersionarEExcluirCategorias'
)
BEGIN
    CREATE TABLE [OperacoesExclusaoCategoria] (
        [AutorId] uniqueidentifier NOT NULL,
        [Chave] uniqueidentifier NOT NULL,
        [CategoriaId] uniqueidentifier NOT NULL,
        [NomeCategoria] nvarchar(100) NOT NULL,
        [VersaoEsperada] uniqueidentifier NOT NULL,
        [ExcluidaEmUtc] datetimeoffset NOT NULL,
        [Resultado] nvarchar(24) NOT NULL,
        CONSTRAINT [PK_OperacoesExclusaoCategoria] PRIMARY KEY ([AutorId], [Chave])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123234034_VersionarEExcluirCategorias'
)
BEGIN
    CREATE INDEX [IX_OperacoesExclusaoCategoria_CategoriaId] ON [OperacoesExclusaoCategoria] ([CategoriaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123234034_VersionarEExcluirCategorias'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261123234034_VersionarEExcluirCategorias', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124011336_RegistrarUsoEExclusaoFornecedor'
)
BEGIN
    ALTER TABLE [Fornecedores] ADD [UtilizadoEmCompra] bit NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124011336_RegistrarUsoEExclusaoFornecedor'
)
BEGIN
    ALTER TABLE [Fornecedores] ADD [Versao] uniqueidentifier NOT NULL DEFAULT (NEWID());
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124011336_RegistrarUsoEExclusaoFornecedor'
)
BEGIN
    EXEC(N'
    UPDATE f SET [UtilizadoEmCompra] = 1
    FROM [Fornecedores] AS f
    WHERE EXISTS (SELECT 1 FROM [ComprasMateriasPrimas] AS c WHERE c.[FornecedorId] = f.[Id]);');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124011336_RegistrarUsoEExclusaoFornecedor'
)
BEGIN
    EXEC(N'
    CREATE TRIGGER [TR_ComprasMateriasPrimas_RegistrarUsoFornecedor]
    ON [ComprasMateriasPrimas] AFTER INSERT, UPDATE
    AS
    BEGIN
        SET NOCOUNT ON;
        IF NOT UPDATE([FornecedorId]) RETURN;

        UPDATE f SET [UtilizadoEmCompra] = 1
        FROM [Fornecedores] AS f
        WHERE (f.[UtilizadoEmCompra] = 0 OR f.[UtilizadoEmCompra] IS NULL)
        AND (
            EXISTS (SELECT 1 FROM inserted AS i WHERE i.[FornecedorId] = f.[Id])
            OR EXISTS (SELECT 1 FROM deleted AS d WHERE d.[FornecedorId] = f.[Id])
        );
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124011336_RegistrarUsoEExclusaoFornecedor'
)
BEGIN
    CREATE TABLE [OperacoesExclusaoFornecedor] (
        [Autor] uniqueidentifier NOT NULL,
        [Chave] uniqueidentifier NOT NULL,
        [FornecedorId] uniqueidentifier NOT NULL,
        [Nome] nvarchar(120) NOT NULL,
        [Versao] uniqueidentifier NOT NULL,
        [InstanteUtc] datetimeoffset NOT NULL,
        [Resultado] nvarchar(24) NOT NULL,
        CONSTRAINT [PK_OperacoesExclusaoFornecedor] PRIMARY KEY ([Autor], [Chave])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124011336_RegistrarUsoEExclusaoFornecedor'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261124011336_RegistrarUsoEExclusaoFornecedor', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124012758_AuditarExclusaoVariante'
)
BEGIN
    CREATE TABLE [OperacoesExclusaoVariante] (
        [Autor] uniqueidentifier NOT NULL,
        [Chave] uniqueidentifier NOT NULL,
        [ProdutoId] uniqueidentifier NOT NULL,
        [VarianteId] uniqueidentifier NOT NULL,
        [Identificacao] nvarchar(100) NOT NULL,
        [Versao] varchar(64) NOT NULL,
        [InstanteUtc] datetimeoffset NOT NULL,
        [Resultado] nvarchar(24) NOT NULL,
        CONSTRAINT [PK_OperacoesExclusaoVariante] PRIMARY KEY ([Autor], [Chave])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124012758_AuditarExclusaoVariante'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261124012758_AuditarExclusaoVariante', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124060713_AuditarExclusaoProdutoELimpezaImagens'
)
BEGIN
    CREATE TABLE [LimpezasImagensProdutos] (
        [Id] uniqueidentifier NOT NULL,
        [Chave] nvarchar(512) NOT NULL,
        [ProximaTentativaUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_LimpezasImagensProdutos] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124060713_AuditarExclusaoProdutoELimpezaImagens'
)
BEGIN
    CREATE TABLE [OperacoesExclusaoProduto] (
        [Autor] uniqueidentifier NOT NULL,
        [Chave] uniqueidentifier NOT NULL,
        [ProdutoId] uniqueidentifier NOT NULL,
        [Nome] nvarchar(200) NOT NULL,
        [VariantesJson] nvarchar(max) NOT NULL,
        [Versao] varchar(64) NOT NULL,
        [InstanteUtc] datetimeoffset NOT NULL,
        [Resultado] nvarchar(24) NOT NULL,
        CONSTRAINT [PK_OperacoesExclusaoProduto] PRIMARY KEY ([Autor], [Chave])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124060713_AuditarExclusaoProdutoELimpezaImagens'
)
BEGIN
    CREATE INDEX [IX_LimpezasImagensProdutos_ProximaTentativaUtc_Id] ON [LimpezasImagensProdutos] ([ProximaTentativaUtc], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124060713_AuditarExclusaoProdutoELimpezaImagens'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261124060713_AuditarExclusaoProdutoELimpezaImagens', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124071353_AuditarExclusaoInsumos'
)
BEGIN
    CREATE TABLE [EvidenciasUsoInsumos] (
        [InsumoId] uniqueidentifier NOT NULL,
        [FormaCompraId] uniqueidentifier NOT NULL,
        [Origem] nvarchar(12) NOT NULL,
        [Comprovada] bit NOT NULL,
        CONSTRAINT [PK_EvidenciasUsoInsumos] PRIMARY KEY ([InsumoId], [FormaCompraId], [Origem])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124071353_AuditarExclusaoInsumos'
)
BEGIN
    CREATE TABLE [OperacoesExclusaoInsumo] (
        [Autor] uniqueidentifier NOT NULL,
        [Chave] uniqueidentifier NOT NULL,
        [InsumoId] uniqueidentifier NOT NULL,
        [FormaCompraId] uniqueidentifier NULL,
        [Nome] nvarchar(200) NOT NULL,
        [FormasJson] nvarchar(max) NOT NULL,
        [Versao] varchar(64) NOT NULL,
        [InstanteUtc] datetimeoffset NOT NULL,
        [Resultado] nvarchar(24) NOT NULL,
        CONSTRAINT [PK_OperacoesExclusaoInsumo] PRIMARY KEY ([Autor], [Chave])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124071353_AuditarExclusaoInsumos'
)
BEGIN
    DECLARE @semForma uniqueidentifier = '00000000-0000-0000-0000-000000000000';

    INSERT INTO EvidenciasUsoInsumos (InsumoId, FormaCompraId, Origem, Comprovada)
    SELECT InsumoId, @semForma, N'Compra', 1 FROM ComponentesCompraMateriaPrima
    UNION
    SELECT InsumoId, ApresentacaoId, N'Compra', 1 FROM ComponentesCompraMateriaPrima
    WHERE ApresentacaoId IS NOT NULL;

    -- Rascunhos anteriores podiam substituir componentes sem guardar os identificadores.
    -- O hash de criação não permite reconstruir os componentes removidos.
    IF EXISTS (SELECT 1 FROM ComprasMateriasPrimas)
    BEGIN
        INSERT INTO EvidenciasUsoInsumos (InsumoId, FormaCompraId, Origem, Comprovada)
        SELECT Id, @semForma, N'Compra', 0 FROM InsumosEstoque AS i
        WHERE NOT EXISTS (SELECT 1 FROM EvidenciasUsoInsumos AS u
            WHERE u.InsumoId = i.Id AND u.FormaCompraId = @semForma AND u.Origem = N'Compra')
        UNION ALL
        SELECT InsumoId, Id, N'Compra', 0 FROM FormasCompraInsumo AS f
        WHERE NOT EXISTS (SELECT 1 FROM EvidenciasUsoInsumos AS u
            WHERE u.InsumoId = f.InsumoId AND u.FormaCompraId = f.Id AND u.Origem = N'Compra');
    END;

    -- Os marcadores antigos de contagem possuem apenas o fingerprint da requisição.
    IF EXISTS (SELECT 1 FROM AjustesSemDiferencaInsumo)
        INSERT INTO EvidenciasUsoInsumos (InsumoId, FormaCompraId, Origem, Comprovada)
        SELECT Id, @semForma, N'Contagem', 0 FROM InsumosEstoque;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124071353_AuditarExclusaoInsumos'
)
BEGIN
    EXEC(N'
    CREATE TRIGGER TR_ComponentesCompraMateriaPrima_RegistrarUso
    ON ComponentesCompraMateriaPrima AFTER INSERT, UPDATE, DELETE
    AS
    BEGIN
        SET NOCOUNT ON;
        DECLARE @semForma uniqueidentifier = ''00000000-0000-0000-0000-000000000000'';
        WITH componentes AS (
            SELECT InsumoId, ApresentacaoId FROM inserted
            UNION
            SELECT InsumoId, ApresentacaoId FROM deleted
        ), referencias AS (
            SELECT InsumoId, @semForma AS FormaCompraId FROM componentes
            UNION
            SELECT InsumoId, ApresentacaoId FROM componentes WHERE ApresentacaoId IS NOT NULL
        )
        MERGE EvidenciasUsoInsumos WITH (HOLDLOCK) AS alvo
        USING referencias AS origem
        ON alvo.InsumoId = origem.InsumoId AND alvo.FormaCompraId = origem.FormaCompraId AND alvo.Origem = N''Compra''
        WHEN MATCHED AND alvo.Comprovada = 0 THEN UPDATE SET Comprovada = 1
        WHEN NOT MATCHED THEN INSERT (InsumoId, FormaCompraId, Origem, Comprovada)
            VALUES (origem.InsumoId, origem.FormaCompraId, N''Compra'', 1);
    END;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124071353_AuditarExclusaoInsumos'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261124071353_AuditarExclusaoInsumos', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124203428_AuditarExclusaoReceitas'
)
BEGIN
    CREATE TABLE [OperacoesExclusaoReceita] (
        [Autor] uniqueidentifier NOT NULL,
        [Chave] uniqueidentifier NOT NULL,
        [ReceitaId] uniqueidentifier NOT NULL,
        [RevisaoId] uniqueidentifier NULL,
        [Nome] nvarchar(120) NOT NULL,
        [RevisoesJson] nvarchar(max) NOT NULL,
        [Token] uniqueidentifier NOT NULL,
        [InstanteUtc] datetimeoffset NOT NULL,
        [Resultado] nvarchar(24) NOT NULL,
        CONSTRAINT [PK_OperacoesExclusaoReceita] PRIMARY KEY ([Autor], [Chave])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261124203428_AuditarExclusaoReceitas'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261124203428_AuditarExclusaoReceitas', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125044134_AdicionarEmailComercial'
)
BEGIN
    ALTER TABLE [ConfiguracoesAtendimento] ADD [EmailComercial] nvarchar(254) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125044134_AdicionarEmailComercial'
)
BEGIN
    ALTER TABLE [ConfiguracoesAtendimento] ADD [EmailComercialHabilitado] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125044134_AdicionarEmailComercial'
)
BEGIN
    EXEC(N'ALTER TABLE [ConfiguracoesAtendimento] ADD CONSTRAINT [CK_ConfiguracoesAtendimento_EmailComercial] CHECK ([EmailComercialHabilitado] = 0 OR [EmailComercial] IS NOT NULL)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125044134_AdicionarEmailComercial'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125044134_AdicionarEmailComercial', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125170254_PreservarHistoricoPix'
)
BEGIN
    ALTER TABLE [ConfiguracoesPixManual] ADD [Revisao] bigint NOT NULL DEFAULT CAST(1 AS bigint);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125170254_PreservarHistoricoPix'
)
BEGIN
    CREATE TABLE [AlteracoesConfiguracaoPix] (
        [AutorId] uniqueidentifier NOT NULL,
        [Chave] uniqueidentifier NOT NULL,
        [Hash] varchar(64) NOT NULL,
        [ResultadoJson] nvarchar(max) NOT NULL,
        [RegistradaEmUtc] datetimeoffset NOT NULL,
        CONSTRAINT [PK_AlteracoesConfiguracaoPix] PRIMARY KEY ([AutorId], [Chave])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125170254_PreservarHistoricoPix'
)
BEGIN
    CREATE TABLE [SnapshotsPixPedidos] (
        [PedidoId] uniqueidentifier NOT NULL,
        [Revisao] bigint NULL,
        [DadosJson] nvarchar(max) NULL,
        CONSTRAINT [PK_SnapshotsPixPedidos] PRIMARY KEY ([PedidoId]),
        CONSTRAINT [FK_SnapshotsPixPedidos_Pedidos_PedidoId] FOREIGN KEY ([PedidoId]) REFERENCES [Pedidos] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261125170254_PreservarHistoricoPix'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261125170254_PreservarHistoricoPix', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129063632_RegistrarRevisoesVendaExterna'
)
BEGIN
    CREATE TABLE [RevisoesVendaExterna] (
        [Id] uniqueidentifier NOT NULL,
        [VendaId] uniqueidentifier NOT NULL,
        [Numero] int NOT NULL,
        [Tipo] nvarchar(24) NOT NULL,
        [VersaoAnterior] uniqueidentifier NOT NULL,
        [VersaoResultante] uniqueidentifier NOT NULL,
        [Motivo] nvarchar(500) NOT NULL,
        [AutorId] uniqueidentifier NOT NULL,
        [RegistradaEmUtc] datetimeoffset NOT NULL,
        [Antes] nvarchar(max) NOT NULL,
        [Depois] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_RevisoesVendaExterna] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_RevisoesVendaExterna_Numero] CHECK ([Numero] > 0),
        CONSTRAINT [FK_RevisoesVendaExterna_VendasExternas_VendaId] FOREIGN KEY ([VendaId]) REFERENCES [VendasExternas] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129063632_RegistrarRevisoesVendaExterna'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RevisoesVendaExterna_VendaId_Numero] ON [RevisoesVendaExterna] ([VendaId], [Numero]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129063632_RegistrarRevisoesVendaExterna'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261129063632_RegistrarRevisoesVendaExterna', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129065423_RastrearCorrecaoEstoqueVendaExterna'
)
BEGIN
    DROP INDEX [IX_ItensVendaExterna_VendaId_VarianteId] ON [ItensVendaExterna];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129065423_RastrearCorrecaoEstoqueVendaExterna'
)
BEGIN
    DROP INDEX [IX_BaixasVendaExterna_ItemId_LoteId] ON [BaixasVendaExterna];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129065423_RastrearCorrecaoEstoqueVendaExterna'
)
BEGIN
    ALTER TABLE [ItensVendaExterna] ADD [Vigente] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129065423_RastrearCorrecaoEstoqueVendaExterna'
)
BEGIN
    ALTER TABLE [BaixasVendaExterna] ADD [Ordem] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129065423_RastrearCorrecaoEstoqueVendaExterna'
)
BEGIN
    ALTER TABLE [BaixasVendaExterna] ADD [RevisaoId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129065423_RastrearCorrecaoEstoqueVendaExterna'
)
BEGIN
    CREATE TABLE [RecomposicoesVendaExterna] (
        [MovimentoId] uniqueidentifier NOT NULL,
        [VendaId] uniqueidentifier NOT NULL,
        [ItemId] uniqueidentifier NOT NULL,
        [RevisaoId] uniqueidentifier NOT NULL,
        [BaixaOrigemId] uniqueidentifier NOT NULL,
        [LoteId] uniqueidentifier NOT NULL,
        [Quantidade] int NOT NULL,
        [AutorId] uniqueidentifier NOT NULL,
        [RegistradaEmUtc] datetimeoffset NOT NULL,
        [Ordem] int NOT NULL,
        CONSTRAINT [PK_RecomposicoesVendaExterna] PRIMARY KEY ([MovimentoId]),
        CONSTRAINT [CK_RecomposicoesVendaExterna_Quantidade] CHECK ([Quantidade] > 0),
        CONSTRAINT [FK_RecomposicoesVendaExterna_BaixasVendaExterna_BaixaOrigemId] FOREIGN KEY ([BaixaOrigemId]) REFERENCES [BaixasVendaExterna] ([MovimentoId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RecomposicoesVendaExterna_ItensVendaExterna_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [ItensVendaExterna] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RecomposicoesVendaExterna_LotesProdutoAcabado_LoteId] FOREIGN KEY ([LoteId]) REFERENCES [LotesProdutoAcabado] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RecomposicoesVendaExterna_MovimentosProdutoAcabado_MovimentoId] FOREIGN KEY ([MovimentoId]) REFERENCES [MovimentosProdutoAcabado] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RecomposicoesVendaExterna_RevisoesVendaExterna_RevisaoId] FOREIGN KEY ([RevisaoId]) REFERENCES [RevisoesVendaExterna] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RecomposicoesVendaExterna_VendasExternas_VendaId] FOREIGN KEY ([VendaId]) REFERENCES [VendasExternas] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129065423_RastrearCorrecaoEstoqueVendaExterna'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ItensVendaExterna_VendaId_VarianteId] ON [ItensVendaExterna] ([VendaId], [VarianteId]) WHERE [Vigente] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129065423_RastrearCorrecaoEstoqueVendaExterna'
)
BEGIN
    CREATE INDEX [IX_BaixasVendaExterna_ItemId_LoteId] ON [BaixasVendaExterna] ([ItemId], [LoteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129065423_RastrearCorrecaoEstoqueVendaExterna'
)
BEGIN
    CREATE INDEX [IX_BaixasVendaExterna_RevisaoId] ON [BaixasVendaExterna] ([RevisaoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129065423_RastrearCorrecaoEstoqueVendaExterna'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RecomposicoesVendaExterna_BaixaOrigemId_RevisaoId] ON [RecomposicoesVendaExterna] ([BaixaOrigemId], [RevisaoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129065423_RastrearCorrecaoEstoqueVendaExterna'
)
BEGIN
    CREATE INDEX [IX_RecomposicoesVendaExterna_ItemId] ON [RecomposicoesVendaExterna] ([ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129065423_RastrearCorrecaoEstoqueVendaExterna'
)
BEGIN
    CREATE INDEX [IX_RecomposicoesVendaExterna_LoteId] ON [RecomposicoesVendaExterna] ([LoteId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129065423_RastrearCorrecaoEstoqueVendaExterna'
)
BEGIN
    CREATE INDEX [IX_RecomposicoesVendaExterna_RevisaoId] ON [RecomposicoesVendaExterna] ([RevisaoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129065423_RastrearCorrecaoEstoqueVendaExterna'
)
BEGIN
    CREATE INDEX [IX_RecomposicoesVendaExterna_VendaId] ON [RecomposicoesVendaExterna] ([VendaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129065423_RastrearCorrecaoEstoqueVendaExterna'
)
BEGIN
    ALTER TABLE [BaixasVendaExterna] ADD CONSTRAINT [FK_BaixasVendaExterna_RevisoesVendaExterna_RevisaoId] FOREIGN KEY ([RevisaoId]) REFERENCES [RevisoesVendaExterna] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129065423_RastrearCorrecaoEstoqueVendaExterna'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261129065423_RastrearCorrecaoEstoqueVendaExterna', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130035423_RegistrarEventosFinanceirosVendaExterna'
)
BEGIN
    DROP INDEX [IX_RecebimentosVendaExterna_VendaId] ON [RecebimentosVendaExterna];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130035423_RegistrarEventosFinanceirosVendaExterna'
)
BEGIN
    ALTER TABLE [VendasExternas] ADD [ObrigacaoDesdeUtc] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130035423_RegistrarEventosFinanceirosVendaExterna'
)
BEGIN
    ALTER TABLE [RecebimentosVendaExterna] ADD CONSTRAINT [AK_RecebimentosVendaExterna_VendaId_Id] UNIQUE ([VendaId], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130035423_RegistrarEventosFinanceirosVendaExterna'
)
BEGIN
    CREATE TABLE [CorrecoesRecebimentoVendaExterna] (
        [RecebimentoId] uniqueidentifier NOT NULL,
        [VendaId] uniqueidentifier NOT NULL,
        [SubstitutoId] uniqueidentifier NULL,
        [RevisaoId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_CorrecoesRecebimentoVendaExterna] PRIMARY KEY ([RecebimentoId]),
        CONSTRAINT [CK_CorrecoesRecebimentoVendaExterna_Substituto] CHECK ([SubstitutoId] IS NULL OR [SubstitutoId] <> [RecebimentoId]),
        CONSTRAINT [FK_CorrecoesRecebimentoVendaExterna_RecebimentosVendaExterna_VendaId_RecebimentoId] FOREIGN KEY ([VendaId], [RecebimentoId]) REFERENCES [RecebimentosVendaExterna] ([VendaId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CorrecoesRecebimentoVendaExterna_RecebimentosVendaExterna_VendaId_SubstitutoId] FOREIGN KEY ([VendaId], [SubstitutoId]) REFERENCES [RecebimentosVendaExterna] ([VendaId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CorrecoesRecebimentoVendaExterna_RevisoesVendaExterna_RevisaoId] FOREIGN KEY ([RevisaoId]) REFERENCES [RevisoesVendaExterna] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CorrecoesRecebimentoVendaExterna_VendasExternas_VendaId] FOREIGN KEY ([VendaId]) REFERENCES [VendasExternas] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130035423_RegistrarEventosFinanceirosVendaExterna'
)
BEGIN
    CREATE TABLE [DevolucoesVendaExterna] (
        [Id] uniqueidentifier NOT NULL,
        [VendaId] uniqueidentifier NOT NULL,
        [ValorCentavos] bigint NOT NULL,
        [Data] date NOT NULL,
        [Meio] nvarchar(12) NOT NULL,
        [RecebimentoId] uniqueidentifier NULL,
        [Referencia] nvarchar(120) NULL,
        [RevisaoId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_DevolucoesVendaExterna] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_DevolucoesVendaExterna_Valor] CHECK ([ValorCentavos] > 0),
        CONSTRAINT [FK_DevolucoesVendaExterna_RecebimentosVendaExterna_VendaId_RecebimentoId] FOREIGN KEY ([VendaId], [RecebimentoId]) REFERENCES [RecebimentosVendaExterna] ([VendaId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DevolucoesVendaExterna_RevisoesVendaExterna_RevisaoId] FOREIGN KEY ([RevisaoId]) REFERENCES [RevisoesVendaExterna] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DevolucoesVendaExterna_VendasExternas_VendaId] FOREIGN KEY ([VendaId]) REFERENCES [VendasExternas] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130035423_RegistrarEventosFinanceirosVendaExterna'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CorrecoesRecebimentoVendaExterna_RevisaoId] ON [CorrecoesRecebimentoVendaExterna] ([RevisaoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130035423_RegistrarEventosFinanceirosVendaExterna'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_CorrecoesRecebimentoVendaExterna_SubstitutoId] ON [CorrecoesRecebimentoVendaExterna] ([SubstitutoId]) WHERE [SubstitutoId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130035423_RegistrarEventosFinanceirosVendaExterna'
)
BEGIN
    CREATE INDEX [IX_CorrecoesRecebimentoVendaExterna_VendaId_RecebimentoId] ON [CorrecoesRecebimentoVendaExterna] ([VendaId], [RecebimentoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130035423_RegistrarEventosFinanceirosVendaExterna'
)
BEGIN
    CREATE INDEX [IX_CorrecoesRecebimentoVendaExterna_VendaId_SubstitutoId] ON [CorrecoesRecebimentoVendaExterna] ([VendaId], [SubstitutoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130035423_RegistrarEventosFinanceirosVendaExterna'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DevolucoesVendaExterna_RevisaoId] ON [DevolucoesVendaExterna] ([RevisaoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130035423_RegistrarEventosFinanceirosVendaExterna'
)
BEGIN
    CREATE INDEX [IX_DevolucoesVendaExterna_VendaId_RecebimentoId] ON [DevolucoesVendaExterna] ([VendaId], [RecebimentoId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130035423_RegistrarEventosFinanceirosVendaExterna'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130035423_RegistrarEventosFinanceirosVendaExterna', N'10.0.13');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130050701_RastrearUploadImagensAzure'
)
BEGIN
    ALTER TABLE [LimpezasImagensProdutos] ADD [UploadId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130050701_RastrearUploadImagensAzure'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130050701_RastrearUploadImagensAzure', N'10.0.13');
END;

COMMIT;
GO

