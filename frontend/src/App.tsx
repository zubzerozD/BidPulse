import { useCallback, useEffect, useState } from "react";
import {
  BellRing,
  ChevronLeft,
  ChevronRight,
  LogOut,
  PlusCircle,
  RefreshCw,
  Search,
  Settings,
  ShieldCheck,
  Sparkles,
  UserCheck,
} from "lucide-react";
import { AuthView } from "./components/AuthView";
import { KpiCards } from "./components/KpiCards";
import { OpportunityDetailModal } from "./components/OpportunityDetailModal";
import { IngestModal, RulesModal } from "./components/AdminModals";
import { api } from "./services/api";
import type {
  AuthResponse,
  DashboardMetrics,
  OpportunityDetail,
  OpportunityStatus,
  OpportunitySummary,
} from "./types";

const STORAGE_KEY = "bidpulse_auth";

const STATUS_BADGE_MAP: Record<OpportunityStatus, string> = {
  New: "bg-sky-100 text-sky-800 border-sky-200",
  Analyzed: "bg-indigo-100 text-indigo-800 border-indigo-200",
  AlertSent: "bg-emerald-100 text-emerald-800 border-emerald-200",
  Discarded: "bg-slate-200 text-slate-600 border-slate-300",
};

export default function App() {
  const [auth, setAuth] = useState<AuthResponse | null>(() => {
    try {
      const saved = localStorage.getItem(STORAGE_KEY);
      return saved ? (JSON.parse(saved) as AuthResponse) : null;
    } catch {
      return null;
    }
  });

  const [opportunities, setOpportunities] = useState<OpportunitySummary[]>([]);
  const [metrics, setMetrics] = useState<DashboardMetrics | null>(null);
  const [selectedDetail, setSelectedDetail] = useState<OpportunityDetail | null>(null);

  const [search, setSearch] = useState("");
  const [statusFilter, setStatusFilter] = useState<OpportunityStatus | "">("");
  const [minScore, setMinScore] = useState(0);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);

  const [loading, setLoading] = useState(false);
  const [syncing, setSyncing] = useState(false);
  const [banner, setBanner] = useState<{ type: "success" | "error"; text: string } | null>(
    null
  );

  const [ingestModalOpen, setIngestModalOpen] = useState(false);
  const [rulesModalOpen, setRulesModalOpen] = useState(false);

  const token = auth?.accessToken ?? null;
  const isAdmin = auth?.user.role === "Admin";

  const handleAuthenticated = (data: AuthResponse) => {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(data));
    setAuth(data);
    setBanner(null);
  };

  const handleLogout = () => {
    localStorage.removeItem(STORAGE_KEY);
    setAuth(null);
    setOpportunities([]);
    setMetrics(null);
    setSelectedDetail(null);
  };

  const loadDashboard = useCallback(async () => {
    if (!token) return;
    setLoading(true);
    try {
      const [paged, stats] = await Promise.all([
        api.getOpportunities(token, {
          minScore,
          status: statusFilter,
          search,
          page,
          pageSize: 8,
        }),
        api.getMetrics(token),
      ]);
      setOpportunities(paged.items);
      setTotalPages(Math.max(1, paged.totalPages));
      setTotalCount(paged.totalCount);
      setMetrics(stats);
    } catch (err) {
      const message = err instanceof Error ? err.message : "Error cargando datos";
      if (message.includes("401")) {
        handleLogout();
      } else {
        setBanner({ type: "error", text: message });
      }
    } finally {
      setLoading(false);
    }
  }, [token, minScore, statusFilter, search, page]);

  useEffect(() => {
    loadDashboard();
  }, [loadDashboard]);

  const handleSyncNow = async () => {
    if (!token) return;
    setSyncing(true);
    setBanner(null);
    try {
      const result = await api.triggerSync(token);
      setBanner({
        type: "success",
        text: `Sincronización completada: ${result.totalFetched} consultadas · ${result.newIngested} nuevas analizadas con IA · ${result.duplicatesSkipped} duplicadas omitidas · ${result.alertsTriggered} alertas Webhook enviadas.`,
      });
      await loadDashboard();
    } catch (err) {
      setBanner({
        type: "error",
        text: err instanceof Error ? err.message : "Error ejecutando sincronización",
      });
    } finally {
      setSyncing(false);
    }
  };

  const handleStatusChange = async (id: string, newStatus: OpportunityStatus) => {
    if (!token) return;
    try {
      const updated = await api.updateStatus(token, id, newStatus);
      setOpportunities((prev) =>
        prev.map((item) => (item.id === id ? { ...item, status: updated.status } : item))
      );
      if (selectedDetail?.id === id) {
        setSelectedDetail(updated);
      }
      const stats = await api.getMetrics(token);
      setMetrics(stats);
    } catch (err) {
      setBanner({
        type: "error",
        text: err instanceof Error ? err.message : "No se pudo actualizar el estado",
      });
    }
  };

  const openDetail = async (id: string) => {
    if (!token) return;
    try {
      const detail = await api.getOpportunityById(token, id);
      setSelectedDetail(detail);
    } catch (err) {
      setBanner({
        type: "error",
        text: err instanceof Error ? err.message : "Error cargando detalle",
      });
    }
  };

  if (!auth) {
    return <AuthView onAuthenticated={handleAuthenticated} />;
  }

  return (
    <div className="min-h-screen bg-slate-50 flex flex-col">
      {/* Top Navbar */}
      <header className="bg-slate-900 text-white border-b border-slate-800 sticky top-0 z-30">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 h-16 flex items-center justify-between gap-4">
          <div className="flex items-center gap-3">
            <div className="h-9 w-9 rounded-lg bg-indigo-500 flex items-center justify-center shadow-md shadow-indigo-500/30">
              <Sparkles className="w-5 h-5 text-white" />
            </div>
            <div>
              <div className="flex items-center gap-2">
                <span className="font-bold text-lg tracking-tight">BidPulse</span>
                <span className="hidden sm:inline-block text-[11px] font-medium px-2 py-0.5 rounded bg-slate-800 text-slate-300 border border-slate-700">
                  .NET 8 + Gemini IA
                </span>
              </div>
              <p className="text-xs text-slate-400 hidden sm:block">
                Detección inteligente de licitaciones y oportunidades B2B
              </p>
            </div>
          </div>

          <div className="flex items-center gap-3">
            <div className="text-right hidden md:block">
              <p className="text-xs font-semibold text-white">{auth.user.fullName}</p>
              <p className="text-[11px] text-slate-400">{auth.user.email}</p>
            </div>

            <span
              className={`inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-xs font-semibold ${
                isAdmin
                  ? "bg-indigo-500/20 text-indigo-300 border border-indigo-400/30"
                  : "bg-emerald-500/20 text-emerald-300 border border-emerald-400/30"
              }`}
            >
              {isAdmin ? (
                <ShieldCheck className="w-3.5 h-3.5" />
              ) : (
                <UserCheck className="w-3.5 h-3.5" />
              )}
              {auth.user.role}
            </span>

            <button
              type="button"
              onClick={handleLogout}
              title="Cerrar sesión"
              className="p-2 rounded-lg text-slate-300 hover:text-white hover:bg-slate-800 transition"
            >
              <LogOut className="w-4 h-4" />
            </button>
          </div>
        </div>
      </header>

      {/* Main Content */}
      <main className="flex-1 max-w-7xl w-full mx-auto px-4 sm:px-6 lg:px-8 py-6 space-y-6">
        {banner && (
          <div
            className={`px-4 py-3 rounded-xl border text-sm font-medium flex items-center justify-between ${
              banner.type === "success"
                ? "bg-emerald-50 border-emerald-200 text-emerald-800"
                : "bg-rose-50 border-rose-200 text-rose-800"
            }`}
          >
            <span>{banner.text}</span>
            <button
              type="button"
              onClick={() => setBanner(null)}
              className="text-xs underline ml-4 shrink-0"
            >
              Ocultar
            </button>
          </div>
        )}

        <KpiCards metrics={metrics} />

        {/* Toolbar & Filters */}
        <section className="bg-white rounded-xl border border-slate-200 p-4 shadow-sm space-y-4">
          <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-4">
            <div className="flex flex-col sm:flex-row flex-1 gap-3">
              <div className="relative flex-1">
                <Search className="w-4 h-4 text-slate-400 absolute left-3 top-2.5" />
                <input
                  type="text"
                  value={search}
                  onChange={(e) => {
                    setSearch(e.target.value);
                    setPage(1);
                  }}
                  placeholder="Buscar por código, título, organismo o tecnología..."
                  className="w-full pl-9 pr-3 py-2 text-sm border border-slate-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-indigo-500"
                />
              </div>

              <select
                value={statusFilter}
                onChange={(e) => {
                  setStatusFilter(e.target.value as OpportunityStatus | "");
                  setPage(1);
                }}
                className="px-3 py-2 text-sm border border-slate-300 rounded-lg bg-white focus:outline-none focus:ring-2 focus:ring-indigo-500"
              >
                <option value="">Todos los estados</option>
                <option value="New">New</option>
                <option value="Analyzed">Analyzed</option>
                <option value="AlertSent">AlertSent</option>
                <option value="Discarded">Discarded</option>
              </select>
            </div>

            <div className="flex items-center gap-3 min-w-[210px]">
              <label className="text-xs font-semibold text-slate-600 whitespace-nowrap">
                Min Score IA: <span className="text-indigo-600">{minScore}</span>
              </label>
              <input
                type="range"
                min={0}
                max={95}
                step={5}
                value={minScore}
                onChange={(e) => {
                  setMinScore(Number(e.target.value));
                  setPage(1);
                }}
                className="w-full accent-indigo-600"
              />
            </div>
          </div>

          {isAdmin && (
            <div className="pt-3 border-t border-slate-100 flex flex-wrap items-center justify-between gap-3">
              <p className="text-xs text-slate-500">
                Controles de Administrador (RBAC): dispara ingesta manual, configura reglas IA o inyecta scrapers.
              </p>
              <div className="flex flex-wrap items-center gap-2">
                <button
                  type="button"
                  onClick={() => setRulesModalOpen(true)}
                  className="inline-flex items-center gap-1.5 px-3 py-2 rounded-lg border border-slate-300 bg-white hover:bg-slate-50 text-slate-700 text-xs font-semibold transition"
                >
                  <Settings className="w-4 h-4" />
                  Reglas IA / Webhook
                </button>
                <button
                  type="button"
                  onClick={() => setIngestModalOpen(true)}
                  className="inline-flex items-center gap-1.5 px-3 py-2 rounded-lg border border-indigo-200 bg-indigo-50 hover:bg-indigo-100 text-indigo-700 text-xs font-semibold transition"
                >
                  <PlusCircle className="w-4 h-4" />
                  Inyectar Licitación
                </button>
                <button
                  type="button"
                  disabled={syncing}
                  onClick={handleSyncNow}
                  className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg bg-indigo-600 hover:bg-indigo-700 text-white text-xs font-semibold shadow-sm transition disabled:opacity-50"
                >
                  <RefreshCw className={`w-4 h-4 ${syncing ? "animate-spin" : ""}`} />
                  {syncing ? "Sincronizando..." : "Sincronizar Ahora (Ingesta + IA)"}
                </button>
              </div>
            </div>
          )}
        </section>

        {/* Opportunities Table */}
        <section className="bg-white rounded-xl border border-slate-200 shadow-sm overflow-hidden">
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse">
              <thead>
                <tr className="bg-slate-50 border-b border-slate-200 text-[11px] font-bold uppercase tracking-wider text-slate-500">
                  <th className="py-3.5 px-4">Código / Fuente</th>
                  <th className="py-3.5 px-4">Oportunidad & Organismo</th>
                  <th className="py-3.5 px-4">Score IA</th>
                  <th className="py-3.5 px-4">Monto Est.</th>
                  <th className="py-3.5 px-4">Estado</th>
                  <th className="py-3.5 px-4 text-right">Análisis</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100 text-sm">
                {loading && opportunities.length === 0 ? (
                  <tr>
                    <td colSpan={6} className="py-12 text-center text-slate-500">
                      Cargando oportunidades...
                    </td>
                  </tr>
                ) : opportunities.length === 0 ? (
                  <tr>
                    <td colSpan={6} className="py-12 text-center text-slate-500">
                      No se encontraron oportunidades con los filtros actuales.
                    </td>
                  </tr>
                ) : (
                  opportunities.map((opp) => {
                    const score = opp.relevanceScore ?? 0;
                    return (
                      <tr key={opp.id} className="hover:bg-slate-50/80 transition">
                        <td className="py-3.5 px-4 align-top whitespace-nowrap">
                          <span className="font-mono text-xs font-semibold px-2 py-0.5 rounded bg-slate-100 text-slate-800">
                            {opp.externalCode}
                          </span>
                          <div className="text-[11px] text-slate-400 mt-1">{opp.source}</div>
                        </td>

                        <td className="py-3.5 px-4 align-top max-w-md">
                          <button
                            type="button"
                            onClick={() => openDetail(opp.id)}
                            className="font-semibold text-slate-900 hover:text-indigo-600 text-left leading-snug"
                          >
                            {opp.title}
                          </button>
                          <p className="text-xs text-slate-500 mt-0.5">{opp.organization}</p>
                          <div className="flex flex-wrap gap-1 mt-1.5">
                            {opp.categoryTags.map((tag) => (
                              <span
                                key={tag}
                                className="px-2 py-0.5 rounded-full bg-slate-100 text-slate-600 text-[10px] font-medium"
                              >
                                {tag}
                              </span>
                            ))}
                          </div>
                        </td>

                        <td className="py-3.5 px-4 align-top whitespace-nowrap">
                          <div className="flex items-center gap-2">
                            <span
                              className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-bold ${
                                score >= 75
                                  ? "bg-emerald-100 text-emerald-800"
                                  : score >= 50
                                    ? "bg-amber-100 text-amber-800"
                                    : "bg-slate-100 text-slate-600"
                              }`}
                            >
                              {opp.relevanceScore ?? "N/A"}
                            </span>
                            {opp.alertDispatched && (
                              <span title="Alerta Webhook enviada">
                                <BellRing className="w-4 h-4 text-emerald-600" />
                              </span>
                            )}
                          </div>
                        </td>

                        <td className="py-3.5 px-4 align-top whitespace-nowrap text-xs font-semibold text-slate-700">
                          {opp.estimatedAmount !== null
                            ? `${opp.estimatedAmount.toLocaleString("es-CL")} ${opp.currency}`
                            : "Por definir"}
                        </td>

                        <td className="py-3.5 px-4 align-top whitespace-nowrap">
                          <select
                            value={opp.status}
                            onChange={(e) =>
                              handleStatusChange(opp.id, e.target.value as OpportunityStatus)
                            }
                            className={`text-xs font-semibold px-2.5 py-1 rounded-lg border cursor-pointer focus:outline-none ${STATUS_BADGE_MAP[opp.status]}`}
                          >
                            <option value="New">New</option>
                            <option value="Analyzed">Analyzed</option>
                            <option value="AlertSent">AlertSent</option>
                            <option value="Discarded">Discarded</option>
                          </select>
                        </td>

                        <td className="py-3.5 px-4 align-top text-right whitespace-nowrap">
                          <button
                            type="button"
                            onClick={() => openDetail(opp.id)}
                            className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg bg-indigo-50 hover:bg-indigo-100 text-indigo-700 text-xs font-semibold transition"
                          >
                            <Sparkles className="w-3.5 h-3.5" />
                            Resumen IA
                          </button>
                        </td>
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>

          {/* Pagination */}
          <div className="px-4 py-3 border-t border-slate-200 bg-slate-50 flex items-center justify-between text-xs text-slate-600">
            <span>
              Mostrando página <strong>{page}</strong> de <strong>{totalPages}</strong> ({totalCount}{" "}
              oportunidades)
            </span>
            <div className="flex items-center gap-1.5">
              <button
                type="button"
                disabled={page <= 1}
                onClick={() => setPage((p) => Math.max(1, p - 1))}
                className="p-1.5 rounded-lg border border-slate-300 bg-white hover:bg-slate-100 disabled:opacity-40"
              >
                <ChevronLeft className="w-4 h-4" />
              </button>
              <button
                type="button"
                disabled={page >= totalPages}
                onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
                className="p-1.5 rounded-lg border border-slate-300 bg-white hover:bg-slate-100 disabled:opacity-40"
              >
                <ChevronRight className="w-4 h-4" />
              </button>
            </div>
          </div>
        </section>
      </main>

      <OpportunityDetailModal
        opportunity={selectedDetail}
        onClose={() => setSelectedDetail(null)}
        onStatusChange={handleStatusChange}
      />

      {token && (
        <>
          <IngestModal
            open={ingestModalOpen}
            token={token}
            onClose={() => setIngestModalOpen(false)}
            onSuccess={(msg) => {
              setBanner({ type: "success", text: msg });
              loadDashboard();
            }}
          />
          <RulesModal
            open={rulesModalOpen}
            token={token}
            onClose={() => setRulesModalOpen(false)}
            onSuccess={(msg) => setBanner({ type: "success", text: msg })}
          />
        </>
      )}
    </div>
  );
}
