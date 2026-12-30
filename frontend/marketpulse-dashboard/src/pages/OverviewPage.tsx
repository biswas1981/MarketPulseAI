import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'
import { useEffect, useMemo, useState, type FormEvent } from 'react'
import {
  evaluateAgentInstruction,
  evaluatePublishGuard,
  getCapabilities,
  getStatus,
  refreshStatus,
} from '../api'
import type { CapabilityDescriptor, GuardedOperationResult, SystemStatus } from '../types'
import { stateClass, stateLabel } from '../statusUtils'

export default function OverviewPage() {
  const [status, setStatus] = useState<SystemStatus | null>(null)
  const [capabilities, setCapabilities] = useState<CapabilityDescriptor[]>([])
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [live, setLive] = useState(false)
  const [instruction, setInstruction] = useState('Summarize authorized earnings notes for MSFT.')
  const [agentResult, setAgentResult] = useState<GuardedOperationResult | null>(null)
  const [publishResult, setPublishResult] = useState<GuardedOperationResult | null>(null)

  const overall = useMemo(() => (status ? stateLabel(status.overallState) : 'Loading'), [status])

  useEffect(() => {
    Promise.all([getStatus(), getCapabilities()])
      .then(([nextStatus, nextCapabilities]) => {
        setStatus(nextStatus)
        setCapabilities(nextCapabilities)
      })
      .catch((err: unknown) => {
        setError(err instanceof Error ? err.message : 'Unable to load dashboard data.')
      })

    const connection = new HubConnectionBuilder()
      .withUrl('/hubs/dashboard')
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build()

    connection.on('statusUpdated', (nextStatus: SystemStatus) => {
      setStatus(nextStatus)
      setLive(true)
    })

    connection
      .start()
      .then(() => setLive(true))
      .catch(() => setLive(false))

    return () => {
      void connection.stop()
    }
  }, [])

  async function onRefresh() {
    setBusy(true)
    setError(null)
    try {
      setStatus(await refreshStatus())
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Refresh failed.')
    } finally {
      setBusy(false)
    }
  }

  async function onEvaluateAgent(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    setError(null)
    try {
      setAgentResult(await evaluateAgentInstruction(instruction))
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Agent guard check failed.')
    } finally {
      setBusy(false)
    }
  }

  async function onEvaluatePublish(approved: boolean) {
    setBusy(true)
    setError(null)
    try {
      setPublishResult(await evaluatePublishGuard(approved ? 2 : 1, approved))
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Publish guard check failed.')
    } finally {
      setBusy(false)
    }
  }

  return (
  <>
      <header className="hero">
        <div>
          <p className="eyebrow">Financial research console</p>
          <h1>Overview</h1>
          <p className="lede">
            Live system status from the API, SQL Server, and module health checks.
          </p>
        </div>
        <div className="hero-actions">
          <span className={stateClass(status?.overallState ?? 'Degraded')}>{overall}</span>
          <span className={live ? 'pill pill-healthy' : 'pill pill-degraded'}>
            {live ? 'SignalR live' : 'SignalR offline'}
          </span>
          <button type="button" onClick={() => void onRefresh()} disabled={busy}>
            {busy ? 'Working…' : 'Refresh status'}
          </button>
        </div>
      </header>

      {status ? <p className="disclaimer">{status.disclaimer}</p> : null}
      {error ? <p className="error">{error}</p> : null}

      <section className="grid">
        <article className="card">
          <h2>Safety policy</h2>
          {status ? (
            <ul className="facts">
              <li>Automated trading: {status.safety.allowAutomatedTrading ? 'enabled' : 'disabled'}</li>
              <li>
                Unapproved YouTube publish:{' '}
                {status.safety.allowUnapprovedYouTubePublish ? 'enabled' : 'disabled'}
              </li>
              <li>
                LLM shell commands:{' '}
                {status.safety.allowLlmGeneratedShellCommands ? 'enabled' : 'disabled'}
              </li>
              <li>Forecasts guaranteed: {status.safety.forecastsAreGuaranteed ? 'yes' : 'no'}</li>
            </ul>
          ) : (
            <p>Loading policy…</p>
          )}
          <p className="muted">{status?.safety.policySummary}</p>
        </article>

        <article className="card">
          <h2>Guard checks</h2>
          <form onSubmit={(event) => void onEvaluateAgent(event)} className="stack">
            <label htmlFor="instruction">Agent instruction</label>
            <textarea
              id="instruction"
              value={instruction}
              onChange={(event) => setInstruction(event.target.value)}
              rows={3}
            />
            <button type="submit" disabled={busy}>
              Evaluate agent instruction
            </button>
          </form>
          {agentResult ? (
            <p className={agentResult.allowed ? 'ok' : 'error'}>{agentResult.reason}</p>
          ) : null}
          <div className="row">
            <button type="button" onClick={() => void onEvaluatePublish(false)} disabled={busy}>
              Test unapproved publish
            </button>
            <button type="button" onClick={() => void onEvaluatePublish(true)} disabled={busy}>
              Test approved publish gate
            </button>
          </div>
          {publishResult ? (
            <p className={publishResult.allowed ? 'ok' : 'error'}>{publishResult.reason}</p>
          ) : null}
        </article>
      </section>

      <section className="card">
        <h2>Module health</h2>
        <div className="modules">
          {(status?.modules ?? []).map((module) => (
            <article key={module.moduleName} className="module">
              <div className="module-head">
                <h3>{module.moduleName}</h3>
                <span className={stateClass(module.state)}>{stateLabel(module.state)}</span>
              </div>
              <p>{module.summary}</p>
              <p className="muted">Checked {new Date(module.checkedAtUtc).toLocaleString()}</p>
            </article>
          ))}
        </div>
      </section>

      <section className="card">
        <h2>Capability roadmap</h2>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Capability</th>
                <th>Status</th>
                <th>Notes</th>
              </tr>
            </thead>
            <tbody>
              {capabilities.map((item) => (
                <tr key={item.id}>
                  <td>{item.name}</td>
                  <td>{item.status}</td>
                  <td>{item.notes}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>
    </>
  )
}