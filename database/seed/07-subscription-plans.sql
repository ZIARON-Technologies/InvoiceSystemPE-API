-- Planes de suscripción, sus beneficios y su traducción al inglés. Después se administran desde la plataforma.
-- Semilla idempotente: solo inserta las filas que faltan; no modifica ni borra datos existentes.
-- Lo ejecuta la migración ReferenceData (dotnet ef database update), dentro de su transacción. Ver database/README.md.
SET NOCOUNT ON;

INSERT INTO [Platform].[SubscriptionPlan] ([Code], [Name], [Description], [MonthlyPrice], [AnnualPrice], [Order], [Recommended], [MaxCompanies], [MaxUsers], [MaxMonthlyDocuments], [AllowsApi], [Active], [CreatedAt])
SELECT v.[Code], v.[Name], v.[Description], v.[MonthlyPrice], v.[AnnualPrice], v.[Order], v.[Recommended], v.[MaxCompanies], v.[MaxUsers], v.[MaxMonthlyDocuments], v.[AllowsApi], 1, SYSUTCDATETIME()
FROM (VALUES
    (N'TRIAL', N'Período de prueba', N'Conoce el panel con hasta tres empresas antes de elegir un plan.', 0, 0, 1, 0, 3, 2, 100, 0),
    (N'BASIC', N'Básico', N'Para un negocio que emite desde el panel.', 39, 390, 2, 0, 1, 2, 1000, 0),
    (N'PRO', N'Pro API', N'Para integrar la facturación a tu propio sistema.', 59, 590, 3, 1, 1, 5, 1500, 1),
    (N'MULTI', N'Multiempresa', N'Para estudios contables y equipos con varias empresas.', 149, 1490, 4, 0, 5, 15, 5000, 1)
) AS v ([Code], [Name], [Description], [MonthlyPrice], [AnnualPrice], [Order], [Recommended], [MaxCompanies], [MaxUsers], [MaxMonthlyDocuments], [AllowsApi])
WHERE NOT EXISTS (SELECT 1 FROM [Platform].[SubscriptionPlan] AS t WHERE t.[Code] = v.[Code]);

INSERT INTO [Platform].[PlanBenefit] ([PlanId], [Order], [Text])
SELECT p.[Id], v.[Order], v.[Text]
FROM (VALUES
    (N'TRIAL', 1, N'30 días para conocer el sistema'),
    (N'TRIAL', 2, N'Hasta 3 empresas, 2 usuarios y 100 comprobantes'),
    (N'TRIAL', 3, N'Todas las pantallas del panel'),
    (N'BASIC', 1, N'1 empresa y 1,000 comprobantes por mes'),
    (N'BASIC', 2, N'Facturas, boletas y notas electrónicas'),
    (N'BASIC', 3, N'PDF, XML, CDR, clientes y reportes'),
    (N'PRO', 1, N'1 empresa y 1,500 comprobantes por mes'),
    (N'PRO', 2, N'API pública para integrar tu sistema'),
    (N'PRO', 3, N'Hasta 5 usuarios'),
    (N'MULTI', 1, N'Hasta 5 empresas y 5,000 comprobantes'),
    (N'MULTI', 2, N'Panel central para estudios contables'),
    (N'MULTI', 3, N'API pública y hasta 15 usuarios')
) AS v ([PlanCode], [Order], [Text])
INNER JOIN [Platform].[SubscriptionPlan] AS p ON p.[Code] = v.[PlanCode]
WHERE NOT EXISTS (SELECT 1 FROM [Platform].[PlanBenefit] AS t WHERE t.[PlanId] = p.[Id] AND t.[Order] = v.[Order]);

INSERT INTO [Platform].[PlanTranslation] ([PlanId], [LanguageId], [Name], [Description], [CreatedAt])
SELECT p.[Id], l.[Id], v.[Name], v.[Description], SYSUTCDATETIME()
FROM (VALUES
    (N'TRIAL', N'en-US', N'Trial period', N'Explore the dashboard with up to three companies before choosing a plan.'),
    (N'BASIC', N'en-US', N'Basic', N'For a business that issues from the dashboard.'),
    (N'PRO', N'en-US', N'Pro API', N'To integrate invoicing into your own system.'),
    (N'MULTI', N'en-US', N'Multi-company', N'For accounting firms and teams with several companies.')
) AS v ([PlanCode], [Language], [Name], [Description])
INNER JOIN [Platform].[SubscriptionPlan] AS p ON p.[Code] = v.[PlanCode]
INNER JOIN [Localization].[Language] AS l ON l.[Code] = v.[Language]
WHERE NOT EXISTS (SELECT 1 FROM [Platform].[PlanTranslation] AS t WHERE t.[PlanId] = p.[Id] AND t.[LanguageId] = l.[Id]);

INSERT INTO [Platform].[PlanTranslationBenefit] ([TranslationId], [Order], [Text])
SELECT tr.[Id], v.[Order], v.[Text]
FROM (VALUES
    (N'TRIAL', N'en-US', 1, N'30 days to explore the system'),
    (N'TRIAL', N'en-US', 2, N'Up to 3 companies, 2 users and 100 documents'),
    (N'TRIAL', N'en-US', 3, N'Every dashboard screen'),
    (N'BASIC', N'en-US', 1, N'1 company and 1,000 documents per month'),
    (N'BASIC', N'en-US', 2, N'Electronic invoices, receipts and notes'),
    (N'BASIC', N'en-US', 3, N'PDF, XML, CDR, customers and reports'),
    (N'PRO', N'en-US', 1, N'1 company and 1,500 documents per month'),
    (N'PRO', N'en-US', 2, N'Public API to integrate your system'),
    (N'PRO', N'en-US', 3, N'Up to 5 users'),
    (N'MULTI', N'en-US', 1, N'Up to 5 companies and 5,000 documents'),
    (N'MULTI', N'en-US', 2, N'Central dashboard for accounting firms'),
    (N'MULTI', N'en-US', 3, N'Public API and up to 15 users')
) AS v ([PlanCode], [Language], [Order], [Text])
INNER JOIN [Platform].[SubscriptionPlan] AS p ON p.[Code] = v.[PlanCode]
INNER JOIN [Localization].[Language] AS l ON l.[Code] = v.[Language]
INNER JOIN [Platform].[PlanTranslation] AS tr ON tr.[PlanId] = p.[Id] AND tr.[LanguageId] = l.[Id]
WHERE NOT EXISTS (SELECT 1 FROM [Platform].[PlanTranslationBenefit] AS t WHERE t.[TranslationId] = tr.[Id] AND t.[Order] = v.[Order]);

