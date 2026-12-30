export type HealthState = 'Healthy' | 'Degraded' | 'Unhealthy' | 'NotConfigured' | number

export interface ModuleHealth {
  moduleName: string
  state: HealthState
  summary: string
  checkedAtUtc: string
  details?: Record<string, string> | null
}

export interface SafetySnapshot {
  allowAutomatedTrading: boolean
  allowUnapprovedYouTubePublish: boolean
  allowLlmGeneratedShellCommands: boolean
  forecastsAreGuaranteed: boolean
  requireHumanApprovalForPublish: boolean
  policySummary: string
}

export interface SystemStatus {
  applicationName: string
  environmentName: string
  checkedAtUtc: string
  overallState: HealthState
  modules: ModuleHealth[]
  safety: SafetySnapshot
  disclaimer: string
}

export interface CapabilityDescriptor {
  id: string
  name: string
  module: string
  status: string
  notes: string
}

export interface AuditLogRecord {
  id: number
  occurredAtUtc: string
  actor: string
  action: string
  resource: string
  details: string
  correlationId?: string | null
  success: boolean
}

export interface GuardedOperationResult {
  allowed: boolean
  reason: string
}

export interface CommandClassification {
  primaryIntent: string
  detectedIntents: string[]
  symbols: string[]
  regions: string[]
  requiresPublishApproval: boolean
  summary: string
}

export interface CommandStep {
  sequence: number
  stepKey: string
  title: string
  status: string
  logOutput?: string | null
  errorMessage?: string | null
  startedAtUtc?: string | null
  completedAtUtc?: string | null
}

export interface CommandArtifact {
  id: string
  artifactType: string
  fileName: string
  relativePath: string
  contentType: string
  sizeBytes: number
  createdAtUtc: string
  downloadUrl?: string | null
}

export interface CommandDetail {
  id: string
  rawText: string
  status: string
  progressPercent: number
  currentTask?: string | null
  currentStepKey?: string | null
  classification: CommandClassification
  planPreview: Array<{ sequence: number; stepKey: string; title: string; description: string }>
  steps: CommandStep[]
  artifacts: CommandArtifact[]
  executionLog: string[]
  errorMessage?: string | null
  requiresApproval: boolean
  canApprove: boolean
  canCancel: boolean
  createdAtUtc: string
  approvedAtUtc?: string | null
  startedAtUtc?: string | null
  completedAtUtc?: string | null
}

export interface CommandSummary {
  id: string
  rawText: string
  status: string
  primaryIntent: string
  progressPercent: number
  currentTask?: string | null
  createdAtUtc: string
  completedAtUtc?: string | null
}
