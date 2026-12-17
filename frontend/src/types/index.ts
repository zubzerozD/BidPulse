export type UserRole = "Admin" | "Analyst";

export type OpportunityStatus = "New" | "Analyzed" | "AlertSent" | "Discarded";

export interface UserProfile {
  id: string;
  fullName: string;
  email: string;
  role: UserRole;
  createdAtUtc: string;
}

export interface AuthResponse {
  accessToken: string;
  expiresAtUtc: string;
  user: UserProfile;
}

export interface OpportunitySummary {
  id: string;
  externalCode: string;
  title: string;
  organization: string;
  estimatedAmount: number | null;
  currency: string;
  source: string;
  publishedAtUtc: string;
  closingAtUtc: string | null;
  status: OpportunityStatus;
  relevanceScore: number | null;
  executiveSummary: string | null;
  categoryTags: string[];
  alertDispatched: boolean;
}

export interface OpportunityDetail extends OpportunitySummary {
  description: string;
  externalUrl: string | null;
  alertDispatchedAtUtc: string | null;
  createdAtUtc: string;
  analyzedAtUtc: string | null;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

export interface DashboardMetrics {
  totalOpportunities: number;
  highRelevanceCount: number;
  alertsSentCount: number;
  averageScore: number;
  newCount: number;
  analyzedCount: number;
  discardedCount: number;
}

export interface SyncResult {
  totalFetched: number;
  newIngested: number;
  duplicatesSkipped: number;
  analyzedCount: number;
  alertsTriggered: number;
  executedAtUtc: string;
  newOpportunities: OpportunitySummary[];
}

export interface MonitoringRule {
  id: string;
  name: string;
  keywords: string[];
  alertThresholdScore: number;
  webhookUrl: string | null;
  isActive: boolean;
  updatedAtUtc: string;
}

export interface ExternalTenderPayload {
  externalCode: string;
  title: string;
  description: string;
  organization: string;
  estimatedAmount: number | null;
  currency: string;
  source: string;
  externalUrl?: string;
}
