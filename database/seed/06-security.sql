-- Grupos de permisos de empresa, permisos y perfiles predefinidos que se copian a cada cuenta nueva.
-- Sus nombres y descripciones están en 05-localization.sql (PermissionGroup.*, Permission.*, RoleTemplate.*).
-- Semilla idempotente: solo inserta las filas que faltan; no modifica ni borra datos existentes.
-- Lo ejecuta la migración ReferenceData (dotnet ef database update), dentro de su transacción. Ver database/README.md.
SET NOCOUNT ON;

INSERT INTO [Security].[PermissionGroup] ([Code], [SortOrder])
SELECT v.[Code], v.[SortOrder]
FROM (VALUES
    (N'sales', 1),
    (N'despatchAdvices', 2),
    (N'catalogs', 3),
    (N'reports', 4),
    (N'settings', 5),
    (N'security', 6)
) AS v ([Code], [SortOrder])
WHERE NOT EXISTS (SELECT 1 FROM [Security].[PermissionGroup] AS t WHERE t.[Code] = v.[Code]);

INSERT INTO [Security].[Permission] ([Code], [PermissionGroupId], [SortOrder])
SELECT v.[Code], g.[Id], v.[SortOrder]
FROM (VALUES
    (N'documents.view', N'sales', 1),
    (N'documents.issue', N'sales', 2),
    (N'notes.issue', N'sales', 3),
    (N'documents.void', N'sales', 4),
    (N'despatchAdvices.view', N'despatchAdvices', 1),
    (N'despatchAdvices.issue', N'despatchAdvices', 2),
    (N'customers.view', N'catalogs', 1),
    (N'customers.edit', N'catalogs', 2),
    (N'products.view', N'catalogs', 3),
    (N'products.edit', N'catalogs', 4),
    (N'reports.view', N'reports', 1),
    (N'company.edit', N'settings', 1),
    (N'company.credentials', N'settings', 2),
    (N'integrations.manage', N'settings', 3),
    (N'security.manage', N'security', 1),
    (N'audit.view', N'security', 2)
) AS v ([Code], [GroupCode], [SortOrder])
INNER JOIN [Security].[PermissionGroup] AS g ON g.[Code] = v.[GroupCode]
WHERE NOT EXISTS (SELECT 1 FROM [Security].[Permission] AS t WHERE t.[Code] = v.[Code]);

INSERT INTO [Security].[RoleTemplate] ([Code], [IsAdmin], [SortOrder])
SELECT v.[Code], v.[IsAdmin], v.[SortOrder]
FROM (VALUES
    (N'administrator', 1, 1),
    (N'seller', 0, 2),
    (N'supervisor', 0, 3),
    (N'accountant', 0, 4),
    (N'readOnly', 0, 5)
) AS v ([Code], [IsAdmin], [SortOrder])
WHERE NOT EXISTS (SELECT 1 FROM [Security].[RoleTemplate] AS t WHERE t.[Code] = v.[Code]);

INSERT INTO [Security].[RoleTemplatePermission] ([RoleTemplateId], [PermissionId])
SELECT r.[Id], p.[Id]
FROM (VALUES
    (N'seller', N'documents.view'),
    (N'seller', N'documents.issue'),
    (N'seller', N'customers.view'),
    (N'seller', N'customers.edit'),
    (N'seller', N'products.view'),
    (N'supervisor', N'documents.view'),
    (N'supervisor', N'documents.issue'),
    (N'supervisor', N'notes.issue'),
    (N'supervisor', N'documents.void'),
    (N'supervisor', N'despatchAdvices.view'),
    (N'supervisor', N'despatchAdvices.issue'),
    (N'supervisor', N'customers.view'),
    (N'supervisor', N'customers.edit'),
    (N'supervisor', N'products.view'),
    (N'supervisor', N'products.edit'),
    (N'supervisor', N'reports.view'),
    (N'accountant', N'documents.view'),
    (N'accountant', N'despatchAdvices.view'),
    (N'accountant', N'customers.view'),
    (N'accountant', N'products.view'),
    (N'accountant', N'reports.view'),
    (N'accountant', N'audit.view'),
    (N'readOnly', N'documents.view'),
    (N'readOnly', N'despatchAdvices.view'),
    (N'readOnly', N'customers.view'),
    (N'readOnly', N'products.view'),
    (N'readOnly', N'reports.view')
) AS v ([RoleCode], [PermissionCode])
INNER JOIN [Security].[RoleTemplate] AS r ON r.[Code] = v.[RoleCode]
INNER JOIN [Security].[Permission] AS p ON p.[Code] = v.[PermissionCode]
WHERE NOT EXISTS (SELECT 1 FROM [Security].[RoleTemplatePermission] AS t WHERE t.[RoleTemplateId] = r.[Id] AND t.[PermissionId] = p.[Id]);

