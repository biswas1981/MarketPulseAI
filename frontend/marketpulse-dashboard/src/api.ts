import type {
  AuditLogRecord,
  CapabilityDescriptor,
  CommandDetail,
  CommandSummary,
  GuardedOperationResult,
  SystemStatus,
} from './types'

async function readJson<T>(response: Response): Promise<T> {
  if (!response.ok) {
    const text = await response.text()
    throw new Error(text || `Request failed with HTTP ${response.status}`)
  }

  return (await response.json()) as T
}

export async function getStatus(): Promise<SystemStatus> {
  return readJson<SystemStatus>(await fetch('/api/system/status'))
}

export async function refreshStatus(): Promise<SystemStatus> {
  return readJson<SystemStatus>(
    await fetch('/api/system/refresh', {
      method: 'POST',
    }),
  )
}

export async function getCapabilities(): Promise<CapabilityDescriptor[]> {
  return readJson<CapabilityDescriptor[]>(await fetch('/api/system/capabilities'))
}

export async function getAudit(take = 25): Promise<AuditLogRecord[]> {
  return readJson<AuditLogRecord[]>(await fetch(`/api/audit?take=${take}`))
}

export async function evaluateAgentInstruction(instruction: string): Promise<GuardedOperationResult> {
  const response = await fetch('/api/safety/agent-guard', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ instruction }),
  })

  const payload = (await response.json()) as GuardedOperationResult
  if (!response.ok && response.status !== 422) {
    throw new Error(payload.reason || `Request failed with HTTP ${response.status}`)
  }

  return payload
}

export async function evaluatePublishGuard(
  approvalState: number,
  explicitUserApproval: boolean,
): Promise<GuardedOperationResult> {
  const response = await fetch('/api/safety/publish-guard', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ approvalState, explicitUserApproval }),
  })

  const payload = (await response.json()) as GuardedOperationResult
  if (!response.ok && response.status !== 422) {
    throw new Error(payload.reason || `Request failed with HTTP ${response.status}`)
  }

  return payload
}

export async function submitCommand(text: string): Promise<CommandDetail> {
  return readJson<CommandDetail>(
    await fetch('/api/commands', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ text }),
    }),
  )
}

export async function getCommand(id: string): Promise<CommandDetail> {
  return readJson<CommandDetail>(await fetch(`/api/commands/${id}`))
}

export async function getCommandHistory(take = 15): Promise<CommandSummary[]> {
  return readJson<CommandSummary[]>(await fetch(`/api/commands/history?take=${take}`))
}

export async function approveCommand(id: string): Promise<CommandDetail> {
  return readJson<CommandDetail>(
    await fetch(`/api/commands/${id}/approve`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ approvedBy: 'dashboard-operator' }),
    }),
  )
}

export async function cancelCommand(id: string): Promise<CommandDetail> {
  return readJson<CommandDetail>(
    await fetch(`/api/commands/${id}/cancel`, {
      method: 'POST',
    }),
  )
}