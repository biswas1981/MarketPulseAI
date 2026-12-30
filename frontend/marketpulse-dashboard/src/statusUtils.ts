import type { HealthState } from './types'

export function stateLabel(state: HealthState): string {
  if (typeof state === 'number') {
    return ['Healthy', 'Degraded', 'Unhealthy', 'NotConfigured'][state] ?? String(state)
  }

  return state
}

export function stateClass(state: HealthState): string {
  return `pill pill-${stateLabel(state).toLowerCase()}`
}