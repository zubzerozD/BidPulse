import { BellRing, Flame, Layers, TrendingUp } from "lucide-react";
import type { DashboardMetrics } from "../types";

interface KpiCardsProps {
  metrics: DashboardMetrics | null;
}

export function KpiCards({ metrics }: KpiCardsProps) {
  const cards = [
    {
      label: "Total Oportunidades",
      value: metrics?.totalOpportunities ?? 0,
      sub: `${metrics?.newCount ?? 0} nuevas · ${metrics?.analyzedCount ?? 0} analizadas`,
      icon: Layers,
      accent: "bg-indigo-50 text-indigo-600",
    },
    {
      label: "Alta Relevancia (≥ 75)",
      value: metrics?.highRelevanceCount ?? 0,
      sub: "Filtradas por IA Gemini",
      icon: Flame,
      accent: "bg-emerald-50 text-emerald-600",
    },
    {
      label: "Alertas Webhook",
      value: metrics?.alertsSentCount ?? 0,
      sub: "Notificadas en tiempo real",
      icon: BellRing,
      accent: "bg-amber-50 text-amber-600",
    },
    {
      label: "Score Promedio IA",
      value: metrics ? `${metrics.averageScore}/100` : "0/100",
      sub: `${metrics?.discardedCount ?? 0} descartadas por baja afinidad`,
      icon: TrendingUp,
      accent: "bg-sky-50 text-sky-600",
    },
  ];

  return (
    <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
      {cards.map((card) => {
        const Icon = card.icon;
        return (
          <div
            key={card.label}
            className="bg-white rounded-xl border border-slate-200 p-4 shadow-sm flex items-start justify-between"
          >
            <div>
              <p className="text-xs font-semibold text-slate-500 uppercase tracking-wide">
                {card.label}
              </p>
              <p className="text-2xl font-bold text-slate-900 mt-1">{card.value}</p>
              <p className="text-xs text-slate-500 mt-1">{card.sub}</p>
            </div>
            <div className={`p-2.5 rounded-lg ${card.accent}`}>
              <Icon className="w-5 h-5" />
            </div>
          </div>
        );
      })}
    </div>
  );
}
