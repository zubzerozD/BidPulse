import { Building2, Calendar, CheckCircle2, ExternalLink, Sparkles, X } from "lucide-react";
import type { OpportunityDetail, OpportunityStatus } from "../types";

interface OpportunityDetailModalProps {
  opportunity: OpportunityDetail | null;
  onClose: () => void;
  onStatusChange: (id: string, status: OpportunityStatus) => Promise<void>;
}

const STATUS_OPTIONS: OpportunityStatus[] = ["New", "Analyzed", "AlertSent", "Discarded"];

export function OpportunityDetailModal({
  opportunity,
  onClose,
  onStatusChange,
}: OpportunityDetailModalProps) {
  if (!opportunity) return null;

  const summaryLines = (opportunity.executiveSummary || "")
    .split("\n")
    .map((l) => l.trim())
    .filter(Boolean);

  const score = opportunity.relevanceScore ?? 0;

  return (
    <div className="fixed inset-0 z-50 bg-slate-950/60 backdrop-blur-sm flex items-center justify-center p-4">
      <div className="bg-white rounded-2xl max-w-2xl w-full max-h-[90vh] overflow-y-auto shadow-2xl border border-slate-200">
        <div className="sticky top-0 bg-white border-b border-slate-200 px-6 py-4 flex items-start justify-between gap-4">
          <div>
            <div className="flex items-center gap-2 flex-wrap">
              <span className="px-2.5 py-0.5 rounded-md bg-slate-100 text-slate-700 font-mono text-xs font-semibold">
                {opportunity.externalCode}
              </span>
              <span className="px-2.5 py-0.5 rounded-md bg-indigo-50 text-indigo-700 text-xs font-medium">
                {opportunity.source}
              </span>
              {opportunity.alertDispatched && (
                <span className="inline-flex items-center gap-1 px-2.5 py-0.5 rounded-md bg-emerald-50 text-emerald-700 text-xs font-semibold">
                  <CheckCircle2 className="w-3.5 h-3.5" />
                  Webhook Enviado
                </span>
              )}
            </div>
            <h2 className="text-lg font-bold text-slate-900 mt-2 leading-snug">
              {opportunity.title}
            </h2>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="p-1.5 rounded-lg text-slate-400 hover:text-slate-700 hover:bg-slate-100"
          >
            <X className="w-5 h-5" />
          </button>
        </div>

        <div className="p-6 space-y-5">
          {/* Score + Status Bar */}
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4 bg-slate-50 p-4 rounded-xl border border-slate-200">
            <div>
              <p className="text-xs font-semibold text-slate-500 uppercase">
                Score de Relevancia IA
              </p>
              <div className="flex items-center gap-3 mt-1.5">
                <span
                  className={`text-2xl font-extrabold ${
                    score >= 75
                      ? "text-emerald-600"
                      : score >= 50
                        ? "text-amber-600"
                        : "text-slate-500"
                  }`}
                >
                  {opportunity.relevanceScore ?? "N/A"}
                  <span className="text-sm font-medium text-slate-400">/100</span>
                </span>
                <div className="flex-1 h-2.5 bg-slate-200 rounded-full overflow-hidden">
                  <div
                    className={`h-full rounded-full ${
                      score >= 75
                        ? "bg-emerald-500"
                        : score >= 50
                          ? "bg-amber-500"
                          : "bg-slate-400"
                    }`}
                    style={{ width: `${score}%` }}
                  />
                </div>
              </div>
            </div>

            <div>
              <label className="block text-xs font-semibold text-slate-500 uppercase mb-1.5">
                Estado de Gestión (Analista)
              </label>
              <select
                value={opportunity.status}
                onChange={(e) =>
                  onStatusChange(opportunity.id, e.target.value as OpportunityStatus)
                }
                className="w-full px-3 py-2 text-sm font-medium border border-slate-300 rounded-lg bg-white focus:outline-none focus:ring-2 focus:ring-indigo-500"
              >
                {STATUS_OPTIONS.map((st) => (
                  <option key={st} value={st}>
                    {st}
                  </option>
                ))}
              </select>
            </div>
          </div>

          {/* 3-Line AI Executive Summary */}
          <div className="rounded-xl bg-gradient-to-br from-indigo-50 to-slate-50 border border-indigo-200 p-4">
            <div className="flex items-center gap-2 text-indigo-800 font-semibold text-sm mb-2.5">
              <Sparkles className="w-4 h-4" />
              Resumen Ejecutivo IA (3 Líneas)
            </div>
            {summaryLines.length > 0 ? (
              <ul className="space-y-1.5 text-sm text-slate-800">
                {summaryLines.map((line, idx) => (
                  <li key={idx} className="leading-relaxed">
                    {line}
                  </li>
                ))}
              </ul>
            ) : (
              <p className="text-sm text-slate-500 italic">
                Aún no se ha generado resumen ejecutivo para esta oportunidad.
              </p>
            )}
          </div>

          {/* Metadata */}
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 text-sm">
            <div className="flex items-center gap-2 text-slate-700">
              <Building2 className="w-4 h-4 text-slate-400 shrink-0" />
              <span className="font-medium">{opportunity.organization}</span>
            </div>
            <div className="flex items-center gap-2 text-slate-700">
              <Calendar className="w-4 h-4 text-slate-400 shrink-0" />
              <span>
                Cierre:{" "}
                {opportunity.closingAtUtc
                  ? new Date(opportunity.closingAtUtc).toLocaleDateString("es-CL")
                  : "Por confirmar"}
              </span>
            </div>
          </div>

          <div>
            <p className="text-xs font-semibold text-slate-500 uppercase mb-1.5">
              Presupuesto Estimado
            </p>
            <p className="text-base font-bold text-slate-900">
              {opportunity.estimatedAmount !== null
                ? `${opportunity.estimatedAmount.toLocaleString("es-CL")} ${opportunity.currency}`
                : "No informado en bases"}
            </p>
          </div>

          <div>
            <p className="text-xs font-semibold text-slate-500 uppercase mb-1.5">
              Descripción Original de la Licitación
            </p>
            <p className="text-sm text-slate-700 leading-relaxed whitespace-pre-line bg-slate-50 p-3.5 rounded-lg border border-slate-200">
              {opportunity.description}
            </p>
          </div>

          {opportunity.categoryTags.length > 0 && (
            <div className="flex flex-wrap gap-1.5">
              {opportunity.categoryTags.map((tag) => (
                <span
                  key={tag}
                  className="px-2.5 py-1 rounded-full bg-slate-100 text-slate-700 text-xs font-medium"
                >
                  #{tag}
                </span>
              ))}
            </div>
          )}

          {opportunity.externalUrl && (
            <div className="pt-2 border-t border-slate-200 flex justify-end">
              <a
                href={opportunity.externalUrl}
                target="_blank"
                rel="noreferrer"
                className="inline-flex items-center gap-1.5 text-sm font-semibold text-indigo-600 hover:text-indigo-800"
              >
                Abrir ficha externa
                <ExternalLink className="w-4 h-4" />
              </a>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
