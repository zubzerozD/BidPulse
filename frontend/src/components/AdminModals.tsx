import { useEffect, useState } from "react";
import { X } from "lucide-react";
import { api } from "../services/api";
import type { ExternalTenderPayload, MonitoringRule } from "../types";

interface IngestModalProps {
  open: boolean;
  token: string;
  onClose: () => void;
  onSuccess: (message: string) => void;
}

export function IngestModal({ open, token, onClose, onSuccess }: IngestModalProps) {
  const [externalCode, setExternalCode] = useState(
    `B2B-${Math.floor(1000 + Math.random() * 9000)}-CL`
  );
  const [title, setTitle] = useState(
    "Plataforma Cloud .NET 8 con Ciberseguridad y Analítica IA"
  );
  const [organization, setOrganization] = useState("Banco B2B Chile S.A.");
  const [description, setDescription] = useState(
    "Desarrollo de software cloud en .NET 8 y React con integración API REST, ciberseguridad Zero-Trust y modelos de IA para scoring."
  );
  const [estimatedAmount, setEstimatedAmount] = useState("95000000");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  if (!open) return null;

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setLoading(true);
    try {
      const payload: ExternalTenderPayload = {
        externalCode,
        title,
        description,
        organization,
        estimatedAmount: estimatedAmount ? Number(estimatedAmount) : null,
        currency: "CLP",
        source: "WebhookScraper",
      };
      const created = await api.ingestExternal(token, payload);
      onSuccess(
        `Licitación ${created.externalCode} analizada por IA (Score: ${created.relevanceScore}/100 · Estado: ${created.status}).`
      );
      setExternalCode(`B2B-${Math.floor(1000 + Math.random() * 9000)}-CL`);
      onClose();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error al inyectar licitación");
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 bg-slate-950/60 backdrop-blur-sm flex items-center justify-center p-4">
      <div className="bg-white rounded-2xl max-w-lg w-full shadow-2xl border border-slate-200 overflow-hidden">
        <div className="px-6 py-4 border-b border-slate-200 flex items-center justify-between">
          <h3 className="text-base font-bold text-slate-900">
            Inyectar Oportunidad Externa (Scraper / Webhook)
          </h3>
          <button
            type="button"
            onClick={onClose}
            className="p-1 rounded-lg text-slate-400 hover:text-slate-700"
          >
            <X className="w-5 h-5" />
          </button>
        </div>

        <form onSubmit={handleSubmit} className="p-6 space-y-3.5">
          {error && (
            <div className="p-3 rounded-lg bg-rose-50 border border-rose-200 text-rose-700 text-xs font-medium">
              {error}
            </div>
          )}

          <div className="grid grid-cols-2 gap-3">
            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Código Externo
              </label>
              <input
                type="text"
                required
                value={externalCode}
                onChange={(e) => setExternalCode(e.target.value)}
                className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
              />
            </div>
            <div>
              <label className="block text-xs font-semibold text-slate-700 mb-1">
                Monto Est. (CLP)
              </label>
              <input
                type="number"
                min="0"
                value={estimatedAmount}
                onChange={(e) => setEstimatedAmount(e.target.value)}
                className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
              />
            </div>
          </div>

          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">
              Título
            </label>
            <input
              type="text"
              required
              value={title}
              onChange={(e) => setTitle(e.target.value)}
              className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
            />
          </div>

          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">
              Organismo / Empresa Compradora
            </label>
            <input
              type="text"
              required
              value={organization}
              onChange={(e) => setOrganization(e.target.value)}
              className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
            />
          </div>

          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">
              Descripción Técnica
            </label>
            <textarea
              rows={3}
              required
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
            />
          </div>

          <div className="flex justify-end gap-2 pt-2">
            <button
              type="button"
              onClick={onClose}
              className="px-4 py-2 text-sm font-medium text-slate-600 hover:bg-slate-100 rounded-lg"
            >
              Cancelar
            </button>
            <button
              type="submit"
              disabled={loading}
              className="px-4 py-2 text-sm font-semibold bg-indigo-600 hover:bg-indigo-700 text-white rounded-lg disabled:opacity-50"
            >
              {loading ? "Analizando con IA..." : "Ingestar y Evaluar con IA"}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}

interface RulesModalProps {
  open: boolean;
  token: string;
  onClose: () => void;
  onSuccess: (message: string) => void;
}

export function RulesModal({ open, token, onClose, onSuccess }: RulesModalProps) {
  const [rule, setRule] = useState<MonitoringRule | null>(null);
  const [name, setName] = useState("");
  const [keywordsCsv, setKeywordsCsv] = useState("");
  const [threshold, setThreshold] = useState(75);
  const [webhookUrl, setWebhookUrl] = useState("");
  const [isActive, setIsActive] = useState(true);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!open) return;
    setError(null);
    api
      .getMonitoringRule(token)
      .then((data) => {
        setRule(data);
        setName(data.name);
        setKeywordsCsv(data.keywords.join(", "));
        setThreshold(data.alertThresholdScore);
        setWebhookUrl(data.webhookUrl || "");
        setIsActive(data.isActive);
      })
      .catch((err) => {
        setError(err instanceof Error ? err.message : "Error cargando reglas");
      });
  }, [open, token]);

  if (!open) return null;

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setLoading(true);
    try {
      const updated = await api.updateMonitoringRule(token, {
        name,
        keywordsCsv,
        alertThresholdScore: threshold,
        webhookUrl: webhookUrl.trim() || null,
        isActive,
      });
      onSuccess(
        `Regla actualizada: Umbral ≥ ${updated.alertThresholdScore} (${updated.keywords.length} palabras clave).`
      );
      onClose();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Error actualizando regla");
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 bg-slate-950/60 backdrop-blur-sm flex items-center justify-center p-4">
      <div className="bg-white rounded-2xl max-w-lg w-full shadow-2xl border border-slate-200 overflow-hidden">
        <div className="px-6 py-4 border-b border-slate-200 flex items-center justify-between">
          <h3 className="text-base font-bold text-slate-900">
            Reglas de Monitoreo IA & Webhook (Admin)
          </h3>
          <button
            type="button"
            onClick={onClose}
            className="p-1 rounded-lg text-slate-400 hover:text-slate-700"
          >
            <X className="w-5 h-5" />
          </button>
        </div>

        <form onSubmit={handleSubmit} className="p-6 space-y-4">
          {error && (
            <div className="p-3 rounded-lg bg-rose-50 border border-rose-200 text-rose-700 text-xs font-medium">
              {error}
            </div>
          )}

          {!rule && !error ? (
            <p className="text-sm text-slate-500">Cargando configuración...</p>
          ) : (
            <>
              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Nombre de la Regla
                </label>
                <input
                  type="text"
                  required
                  value={name}
                  onChange={(e) => setName(e.target.value)}
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Palabras Clave Objetivo (separadas por coma)
                </label>
                <textarea
                  rows={2}
                  required
                  value={keywordsCsv}
                  onChange={(e) => setKeywordsCsv(e.target.value)}
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  Umbral de Alerta Webhook (Score mínimo: {threshold}/100)
                </label>
                <input
                  type="range"
                  min={0}
                  max={100}
                  value={threshold}
                  onChange={(e) => setThreshold(Number(e.target.value))}
                  className="w-full accent-indigo-600"
                />
              </div>

              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  URL de Webhook Discord / Slack (opcional en demo)
                </label>
                <input
                  type="url"
                  placeholder="https://discord.com/api/webhooks/..."
                  value={webhookUrl}
                  onChange={(e) => setWebhookUrl(e.target.value)}
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>

              <label className="flex items-center gap-2 text-sm text-slate-700">
                <input
                  type="checkbox"
                  checked={isActive}
                  onChange={(e) => setIsActive(e.target.checked)}
                  className="rounded border-slate-300 text-indigo-600"
                />
                Disparo automático de alertas Webhook habilitado
              </label>

              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={onClose}
                  className="px-4 py-2 text-sm font-medium text-slate-600 hover:bg-slate-100 rounded-lg"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={loading}
                  className="px-4 py-2 text-sm font-semibold bg-slate-900 hover:bg-slate-800 text-white rounded-lg disabled:opacity-50"
                >
                  {loading ? "Guardando..." : "Guardar Regla"}
                </button>
              </div>
            </>
          )}
        </form>
      </div>
    </div>
  );
}
