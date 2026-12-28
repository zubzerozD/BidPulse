# BidPulse — Sistema Inteligente de Detección de Licitaciones & Oportunidades B2B

**BidPulse** es una plataforma backend y dashboard ejecutivo construida con **.NET 8 (Clean Architecture)**, **PostgreSQL 16 + EF Core 8**, **Google Gemini IA**, **Polly** y **React + TypeScript + Tailwind CSS**.

Resuelve un problema real de equipos comerciales y preventa B2B: monitorear continuamente licitaciones públicas (como la API abierta de **Mercado Público Chile**) y scrapers externos, **deduplicar por `ExternalCode`**, evaluar su afinidad técnica/comercial con **IA (score 0–100 + resumen ejecutivo en 3 líneas)** y disparar **alertas en tiempo real vía Webhook (Discord/Slack)** cuando la oportunidad supera el umbral configurado (`RelevanceScore >= 75`).

---

## Arquitectura & Flujo de Datos

```mermaid
flowchart LR
    subgraph Sources["Fuentes Externas"]
        MP["API Mercado Público Chile"]
        SC["Scrapers Python / Node<br/>POST /api/opportunities/ingest"]
    end

    subgraph Worker["BackgroundService + Orquestador"]
        BG["OpportunityIngestionWorker<br/>(PeriodicTimer)"]
        ORCH["IngestionOrchestrator<br/>(Deduplicación por ExternalCode)"]
    end

    subgraph Resilience["Resiliencia HTTP (Polly)"]
        RETRY["Retry Exponencial + Jitter<br/>& Circuit Breaker"]
    end

    subgraph Intelligence["IA & Notificaciones"]
        AI["GeminiAiAnalyzerService<br/>(Score 0-100 + Resumen 3 líneas)"]
        WH["WebhookAlertService<br/>(Discord / Slack si Score >= 75)"]
    end

    subgraph Core["Clean Architecture .NET 8"]
        API["BidPulse.Api<br/>JWT RBAC + Swagger + ProblemDetails"]
        APP["BidPulse.Application<br/>Casos de Uso + FluentValidation"]
        DOM["BidPulse.Domain<br/>Entidades + Invariantes"]
        DB[("PostgreSQL 16<br/>EF Core 8")]
    end

    UI["Dashboard React + TS + Tailwind"]

    MP --> RETRY --> ORCH
    SC --> API --> ORCH
    BG --> ORCH
    ORCH --> AI --> DOM
    DOM -->|Score >= 75| WH
    ORCH --> DB
    UI <-->|JWT Bearer| API --> APP --> DOM
```

### Estructura de Capas (Clean Architecture)

- **`BidPulse.Domain`**: Entidades con invariantes (`Opportunity`, `User`, `MonitoringRule`), Value Objects (`AiAnalysisResult`), Enums (`UserRole`, `OpportunityStatus`) y excepciones de dominio sin dependencias externas.
- **`BidPulse.Application`**: Casos de uso (`AuthService`, `OpportunityService`, `IngestionOrchestrator`, `MonitoringRuleService`), DTOs, interfaces de abstracción y validadores con **FluentValidation**.
- **`BidPulse.Infrastructure`**: Persistencia con **EF Core 8 + PostgreSQL 16** (y modo InMemory para desarrollo rápido sin contenedores), autenticación **JWT + BCrypt**, clientes HTTP resilientes con **Polly**, worker nativo **`BackgroundService`**, integración con **Google Gemini** (con fallback heurístico inteligente si no hay API Key) y cliente **Mercado Público** (con feed híbrido de respaldo).
- **`BidPulse.Api`**: Controladores REST, RBAC (`[Authorize(Roles = "Admin")]` / `Admin,Analyst`), **GlobalExceptionMiddleware** (RFC 7807 `ProblemDetails`), **Swagger/OpenAPI** con soporte JWT y endpoint `/health`.
- **`tests/BidPulse.UnitTests`**: Suite de pruebas unitarias con **xUnit + Moq + FluentAssertions**.
- **`frontend/`**: SPA en **React 18 + TypeScript + Tailwind CSS**.

---

## Stack Tecnológico

| Capa | Tecnología | Propósito |
| :--- | :--- | :--- |
| **Backend Core** | .NET 8 (ASP.NET Core Web API) | API REST LTS de alto rendimiento |
| **Arquitectura** | Clean Architecture (4 capas) | Desacoplamiento de Dominio, Aplicación e Infraestructura |
| **Base de Datos** | PostgreSQL 16 + EF Core 8 | Persistencia relacional, índice único en `ExternalCode` y LINQ |
| **Seguridad** | JWT Bearer + BCrypt | Autenticación stateless y autorización por roles (`Admin`, `Analyst`) |
| **Background Jobs** | `BackgroundService` + `PeriodicTimer` | Ingesta periódica sin dependencias pesadas |
| **Resiliencia HTTP** | `IHttpClientFactory` + Polly | Retry exponencial con jitter y Circuit Breaker |
| **Validación / Errores** | FluentValidation + RFC 7807 Middleware | Respuestas `ProblemDetails` estandarizadas |
| **Testing** | xUnit + Moq + FluentAssertions | Pruebas unitarias de deduplicación, scoring, alertas y validadores |
| **Frontend Demo** | React 18 + TypeScript + Tailwind CSS | Dashboard con métricas, filtros y resumen IA |
| **Infraestructura** | Docker + Docker Compose + Render | Despliegue reproducible de API + Postgres + Web |

---

## Levantamiento Rápido con Docker Compose

```bash
# 1. Clonar repositorio
git clone https://github.com/<tu-usuario>/BidPulse.git
cd BidPulse

# 2. (Opcional) Copiar variables de entorno si deseas conectar Gemini / Mercado Público / Discord reales
cp .env.example .env

# 3. Levantar PostgreSQL 16 + API .NET 8 + Frontend React
docker-compose up --build
```

Una vez levantado:
- **Dashboard Web (React)**: `http://localhost:3000`
- **Swagger UI (API .NET 8)**: `http://localhost:5000/swagger`
- **Healthcheck**: `http://localhost:5000/health`

> **Modo Demo Zero-Config**: Si dejas `GEMINI_API_KEY`, `MERCADO_PUBLICO_TICKET` y `WEBHOOK_URL` vacíos, el sistema funciona igualmente al 100% usando datos chilenos realistas, el motor heurístico de análisis 3-líneas y trazas estructuradas de Webhook.

---

## Ejecución Local Sin Docker

### Backend (.NET 8)
Por defecto, `appsettings.Development.json` habilita `UseInMemoryDatabase: true` para probar de inmediato sin instalar PostgreSQL local:

```bash
dotnet restore BidPulse.sln
dotnet run --project src/BidPulse.Api --urls http://localhost:5000
```
- Swagger disponible en `http://localhost:5000/swagger`.

### Frontend (React + Vite)
```bash
cd frontend
npm install
npm run dev
```
- Dashboard disponible en `http://localhost:3000` (con proxy `/api` automático hacia `http://localhost:5000`).

---

## Credenciales Demo (Seed Automático)

| Rol | Correo | Contraseña | Permisos |
| :--- | :--- | :--- | :--- |
| **Admin** | `admin@bidpulse.cl` | `Admin123!` | Todo lo de Analista + disparar `/api/jobs/sync`, inyectar `/api/opportunities/ingest` y editar reglas IA/Webhook |
| **Analyst** | `analista@bidpulse.cl` | `Analista123!` | Consultar oportunidades, ver métricas/resúmenes IA y actualizar estados |

---

## Endpoints Esenciales de la API

| Método | Ruta | Rol | Descripción |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/auth/register` | Público | Registra un usuario con rol `Analyst` y retorna JWT Bearer |
| `POST` | `/api/auth/login` | Público | Valida credenciales con BCrypt y emite JWT |
| `GET` | `/api/auth/me` | Autenticado | Perfil del usuario actual |
| `GET` | `/api/opportunities` | `Admin`, `Analyst` | Listado paginado con filtros `minScore`, `status` y `search` |
| `GET` | `/api/opportunities/stats` | `Admin`, `Analyst` | KPIs agregados para el dashboard |
| `GET` | `/api/opportunities/{id}` | `Admin`, `Analyst` | Detalle completo + resumen ejecutivo IA (3 líneas) |
| `PATCH` | `/api/opportunities/{id}/status` | `Admin`, `Analyst` | Actualiza estado (`New`, `Analyzed`, `AlertSent`, `Discarded`) |
| `POST` | `/api/opportunities/ingest` | `Admin` | Ingesta externa unitaria (para scrapers Python/Node) |
| `POST` | `/api/jobs/sync` | `Admin` | Ejecución manual del pipeline Ingesta → IA → Webhook |
| `GET/PUT` | `/api/jobs/rules` | `Admin` | Consulta y actualiza palabras clave, umbral y Webhook URL |

---

## Pruebas Unitarias

```bash
dotnet test BidPulse.sln --verbosity normal
```

La suite cubre:
- Deduplicación estricta por `ExternalCode` (en base de datos y dentro del mismo lote).
- Disparo condicional de Webhook cuando `RelevanceScore >= 75` y transición a `AlertSent`.
- No disparo de Webhook cuando `RelevanceScore < 75` (estado `Analyzed`).
- Invariantes de dominio (`RelevanceScore` fuera de rango 0–100).
- Casos de uso de `AuthService` (conflictos de email y emisión JWT) y `OpportunityService`.
- Analizador heurístico de respaldo (resumen de 3 líneas + etiquetas de rubro).
- Validadores **FluentValidation** (`RegisterRequest`, `ExternalTenderPayload`).

---

## Despliegue en la Nube (Render / Railway)

El repositorio incluye un blueprint [`render.yaml`](render.yaml) listo para desplegar `BidPulse.Api` + PostgreSQL gestionado en **Render** con Swagger habilitado en producción para demostración directa desde el CV.
