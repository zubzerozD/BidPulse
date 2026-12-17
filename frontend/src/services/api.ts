import type {
  AuthResponse,
  DashboardMetrics,
  ExternalTenderPayload,
  MonitoringRule,
  OpportunityDetail,
  OpportunityStatus,
  OpportunitySummary,
  PagedResult,
  SyncResult,
  UserRole,
} from "../types";

const API_BASE_URL = (import.meta.env.VITE_API_URL as string | undefined) || "";

class ApiError extends Error {
  status: number;
  constructor(message: string, status: number) {
    super(message);
    this.status = status;
  }
}

async function request<T>(
  path: string,
  options: RequestInit = {},
  token?: string | null
): Promise<T> {
  const headers: Record<string, string> = {
    "Content-Type": "application/json",
    ...(options.headers as Record<string, string> | undefined),
  };

  if (token) {
    headers.Authorization = `Bearer ${token}`;
  }

  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...options,
    headers,
  });

  if (!response.ok) {
    let message = `Error HTTP ${response.status}`;
    try {
      const problem = await response.json();
      if (problem?.errors) {
        const firstField = Object.values(problem.errors).flat()[0];
        message = (firstField as string) || problem.detail || message;
      } else {
        message = problem?.detail || problem?.title || message;
      }
    } catch {
      // ignore json parse error
    }
    throw new ApiError(message, response.status);
  }

  return response.json() as Promise<T>;
}

export const api = {
  login: (email: string, password: string) =>
    request<AuthResponse>("/api/auth/login", {
      method: "POST",
      body: JSON.stringify({ email, password }),
    }),

  register: (fullName: string, email: string, password: string, role: UserRole) =>
    request<AuthResponse>("/api/auth/register", {
      method: "POST",
      body: JSON.stringify({ fullName, email, password, role }),
    }),

  getOpportunities: (
    token: string,
    params: {
      minScore?: number;
      status?: OpportunityStatus | "";
      search?: string;
      page?: number;
      pageSize?: number;
    }
  ) => {
    const query = new URLSearchParams();
    if (params.minScore && params.minScore > 0) {
      query.set("minScore", String(params.minScore));
    }
    if (params.status) {
      query.set("status", params.status);
    }
    if (params.search?.trim()) {
      query.set("search", params.search.trim());
    }
    query.set("page", String(params.page ?? 1));
    query.set("pageSize", String(params.pageSize ?? 10));

    return request<PagedResult<OpportunitySummary>>(
      `/api/opportunities?${query.toString()}`,
      {},
      token
    );
  },

  getMetrics: (token: string) =>
    request<DashboardMetrics>("/api/opportunities/stats", {}, token),

  getOpportunityById: (token: string, id: string) =>
    request<OpportunityDetail>(`/api/opportunities/${id}`, {}, token),

  updateStatus: (token: string, id: string, status: OpportunityStatus) =>
    request<OpportunityDetail>(
      `/api/opportunities/${id}/status`,
      {
        method: "PATCH",
        body: JSON.stringify({ status }),
      },
      token
    ),

  ingestExternal: (token: string, payload: ExternalTenderPayload) =>
    request<OpportunityDetail>(
      "/api/opportunities/ingest",
      {
        method: "POST",
        body: JSON.stringify(payload),
      },
      token
    ),

  triggerSync: (token: string) =>
    request<SyncResult>("/api/jobs/sync", { method: "POST" }, token),

  getMonitoringRule: (token: string) =>
    request<MonitoringRule>("/api/jobs/rules", {}, token),

  updateMonitoringRule: (
    token: string,
    body: {
      name: string;
      keywordsCsv: string;
      alertThresholdScore: number;
      webhookUrl: string | null;
      isActive: boolean;
    }
  ) =>
    request<MonitoringRule>(
      "/api/jobs/rules",
      {
        method: "PUT",
        body: JSON.stringify(body),
      },
      token
    ),
};
