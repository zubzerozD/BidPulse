using BidPulse.Application.Common.Interfaces;
using BidPulse.Domain.Entities;
using BidPulse.Domain.Enums;
using BidPulse.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BidPulse.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(
        BidPulseDbContext dbContext,
        IPasswordHasher passwordHasher,
        ILogger logger,
        CancellationToken ct = default)
    {
        if (!await dbContext.Users.AnyAsync(ct))
        {
            var admin = new User(
                "Carlos Mendoza (Admin)",
                "admin@bidpulse.cl",
                passwordHasher.Hash("Admin123!"),
                UserRole.Admin);

            var analyst = new User(
                "Valentina Rojas (Analista)",
                "analista@bidpulse.cl",
                passwordHasher.Hash("Analista123!"),
                UserRole.Analyst);

            await dbContext.Users.AddRangeAsync([admin, analyst], ct);
            logger.LogInformation("Seeded default users: admin@bidpulse.cl (Admin) & analista@bidpulse.cl (Analyst).");
        }

        if (!await dbContext.MonitoringRules.AnyAsync(ct))
        {
            var defaultRule = new MonitoringRule(
                name: "Regla Principal TI, Cloud & Ciberseguridad B2B",
                keywordsCsv: "software,cloud,ciberseguridad,desarrollo,.net,react,ia,datos,interoperabilidad,api,licencias,devops",
                alertThresholdScore: 75,
                webhookUrl: null);

            await dbContext.MonitoringRules.AddAsync(defaultRule, ct);
        }

        if (!await dbContext.Opportunities.AnyAsync(ct))
        {
            var seedOpportunities = CreateSeedOpportunities();
            await dbContext.Opportunities.AddRangeAsync(seedOpportunities, ct);
            logger.LogInformation("Seeded {Count} realistic Chilean B2B / Mercado Público opportunities.", seedOpportunities.Count);
        }

        await dbContext.SaveChangesAsync(ct);
    }

    private static List<Opportunity> CreateSeedOpportunities()
    {
        var now = DateTime.UtcNow;
        var list = new List<Opportunity>();

        // 1. Alta relevancia (AlertSent)
        var opp1 = new Opportunity(
            "1542-18-LP26",
            "Modernización Plataforma API REST en .NET 8 y Microservicios Cloud",
            "Contratación de desarrollo de software y arquitectura cloud con interoperabilidad API REST en .NET 8, contenedores Docker, autenticación JWT y CI/CD.",
            "Servicio de Impuestos Internos (SII)",
            145_000_000m,
            "CLP",
            "MercadoPublico",
            "https://www.mercadopublico.cl/Procurement/Modules/RFB/DetailsAcquisition.aspx?idlicitacion=1542-18-LP26",
            now.AddDays(-2),
            now.AddDays(18));
        opp1.ApplyAiAnalysis(new AiAnalysisResult(
            "Alcance: Desarrollo de plataforma API REST sobre .NET 8 y arquitectura cloud contenerizada para el SII.\nAlineación y monto: 145.000.000 CLP; fuerte coincidencia con .net, cloud, api e interoperabilidad (Score 95/100).\nRecomendación: Alta prioridad comercial; asignar equipo de preventa técnica inmediatamente.",
            95,
            ["Desarrollo de Software", "Cloud & DevOps", "Integración B2B"]));
        opp1.MarkAlertSent();
        list.Add(opp1);

        // 2. Alta relevancia (AlertSent)
        var opp2 = new Opportunity(
            "2409-48-LP26",
            "Portal Ciudadano con React, TypeScript y Analítica de Datos IA",
            "Desarrollo frontend en React + TypeScript integrado con servicios backend en la nube, analítica predictiva con IA y monitoreo de ciberseguridad.",
            "Ministerio de Hacienda — ChileAtiende",
            118_000_000m,
            "CLP",
            "MercadoPublico",
            "https://www.mercadopublico.cl/Home",
            now.AddDays(-1),
            now.AddDays(22));
        opp2.ApplyAiAnalysis(new AiAnalysisResult(
            "Alcance: Construcción de portal web en React + TypeScript con módulo de datos e IA para ChileAtiende.\nAlineación y monto: 118.000.000 CLP; coincide en react, ia, datos, desarrollo y ciberseguridad (Score 91/100).\nRecomendación: Oportunidad estratégica de alto margen; iniciar preparación de oferta técnica.",
            91,
            ["Desarrollo de Software", "Datos & IA", "Ciberseguridad"]));
        opp2.MarkAlertSent();
        list.Add(opp2);

        // 3. Alta relevancia (AlertSent)
        var opp3 = new Opportunity(
            "7580-12-LR26",
            "Centro de Operaciones de Ciberseguridad (SOC) y Protección Cloud",
            "Servicio gestionado de ciberseguridad 24/7, respuesta ante incidentes, hardening cloud, revisión de APIs y cumplimiento ISO 27001.",
            "CENABAST — Central de Abastecimiento",
            98_500_000m,
            "CLP",
            "MercadoPublico",
            "https://www.mercadopublico.cl/Home",
            now.AddDays(-3),
            now.AddDays(16));
        opp3.ApplyAiAnalysis(new AiAnalysisResult(
            "Alcance: Operación de SOC 24/7 y aseguramiento cloud + APIs para infraestructura crítica de salud pública.\nAlineación y monto: 98.500.000 CLP; alineado con ciberseguridad, cloud y api (Score 86/100).\nRecomendación: Alta prioridad comercial; validar certificaciones ISO 27001 exigidas en bases.",
            86,
            ["Ciberseguridad", "Cloud & DevOps"]));
        opp3.MarkAlertSent();
        list.Add(opp3);

        // 4. Alta relevancia (AlertSent - B2B Privado)
        var opp4 = new Opportunity(
            "B2B-CL-9041",
            "Integración ERP + Motor de Interoperabilidad Financiera con APIs",
            "Licitación privada B2B para conectar ERP corporativo con pasarelas bancarias mediante microservicios .NET, PostgreSQL y pipelines DevOps.",
            "BancoEstado Microempresas (B2B)",
            76_000_000m,
            "CLP",
            "WebhookScraper",
            "https://www.bancoestado.cl",
            now.AddHours(-18),
            now.AddDays(14));
        opp4.ApplyAiAnalysis(new AiAnalysisResult(
            "Alcance: Integración financiera B2B mediante microservicios .NET y base de datos PostgreSQL.\nAlineación y monto: 76.000.000 CLP; match directo con .net, interoperabilidad, api y devops (Score 84/100).\nRecomendación: Postular con casos de éxito en integración bancaria y arquitectura resiliente.",
            84,
            ["Desarrollo de Software", "Integración B2B", "Cloud & DevOps"]));
        opp4.MarkAlertSent();
        list.Add(opp4);

        // 5. Relevancia media (Analyzed)
        var opp5 = new Opportunity(
            "3314-27-LE26",
            "Renovación de Licencias Microsoft 365 y Soporte Mesa de Ayuda N1",
            "Adquisición anual de licencias de productividad corporativa y mesa de ayuda presencial para 450 funcionarios.",
            "Hospital Digital — MINSAL",
            52_000_000m,
            "CLP",
            "MercadoPublico",
            "https://www.mercadopublico.cl/Home",
            now.AddDays(-4),
            now.AddDays(11));
        opp5.ApplyAiAnalysis(new AiAnalysisResult(
            "Alcance: Suministro de licencias Microsoft 365 y soporte técnico de primer nivel para red asistencial.\nAlineación y monto: 52.000.000 CLP; coincidencia parcial enfocada en licencias (Score 62/100).\nRecomendación: Relevancia media; evaluar si el margen de reventa de licencias justifica la postulación.",
            62,
            ["Licenciamiento", "Servicios TI"]));
        list.Add(opp5);

        // 6. Relevancia media (Analyzed)
        var opp6 = new Opportunity(
            "6102-05-LE26",
            "Digitalización Documental y Almacenamiento Cloud Histórico",
            "Escaneo certificado de expedientes administrativos y carga en repositorio cloud con buscador básico por metadatos.",
            "Tesorería General de la República",
            34_500_000m,
            "CLP",
            "MercadoPublico",
            "https://www.mercadopublico.cl/Home",
            now.AddDays(-5),
            now.AddDays(9));
        opp6.ApplyAiAnalysis(new AiAnalysisResult(
            "Alcance: Digitalización física de archivos y almacenamiento en repositorio cloud institucional.\nAlineación y monto: 34.500.000 CLP; componente operativo alto y bajo desarrollo de software (Score 54/100).\nRecomendación: Evaluar alianza con operador de digitalización si se desea participar por el componente cloud.",
            54,
            ["Cloud & DevOps", "Servicios TI"]));
        list.Add(opp6);

        // 7. Nueva sin analizar aún (New) - útil para probar filtros de estado New
        var opp7 = new Opportunity(
            "8820-19-LP26",
            "Implementación Data Lake Corporativo e Inteligencia de Negocios",
            "Construcción de Data Lake en la nube, pipelines ETL automatizados y tableros ejecutivos para monitoreo operacional.",
            "Codelco División El Teniente (B2B)",
            210_000_000m,
            "CLP",
            "WebhookScraper",
            "https://www.codelco.com",
            now.AddHours(-4),
            now.AddDays(25));
        opp7.ApplyAiAnalysis(new AiAnalysisResult(
            "Alcance: Arquitectura de Data Lake cloud y analítica operacional para faena minera de gran escala.\nAlineación y monto: 210.000.000 CLP; alto potencial en datos, cloud e ia (Score 79/100).\nRecomendación: Pendiente de revisión por analista para confirmar requisitos de seguridad minera.",
            79,
            ["Datos & IA", "Cloud & DevOps"]));
        opp7.ChangeStatus(OpportunityStatus.New);
        list.Add(opp7);

        // 8. Descartada (Discarded)
        var opp8 = new Opportunity(
            "2239-8-LR26",
            "Suministro de Insumos de Oficina y Papelería Corporativa",
            "Adquisición anual de resmas de papel, carpetas, archivadores y útiles de escritorio para oficinas regionales.",
            "Ilustre Municipalidad de Providencia",
            18_500_000m,
            "CLP",
            "MercadoPublico",
            "https://www.mercadopublico.cl/Procurement/Modules/RFB/DetailsAcquisition.aspx?idlicitacion=2239-8-LR26",
            now.AddDays(-6),
            now.AddDays(7));
        opp8.ApplyAiAnalysis(new AiAnalysisResult(
            "Alcance: Compra de suministros de papelería e insumos de oficina no tecnológicos.\nAlineación y monto: 18.500.000 CLP; sin coincidencias con palabras clave TI/Software (Score 12/100).\nRecomendación: Descartar automáticamente; fuera del foco comercial B2B tecnológico.",
            12,
            ["Servicios Generales"]));
        opp8.ChangeStatus(OpportunityStatus.Discarded);
        list.Add(opp8);

        return list;
    }
}
