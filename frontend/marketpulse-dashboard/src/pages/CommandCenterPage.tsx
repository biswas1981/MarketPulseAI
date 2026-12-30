import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'
import { useEffect, useMemo, useState, type FormEvent } from 'react'
import {
  approveCommand,
  cancelCommand,
  getCommandHistory,
  submitCommand,
} from '../api'
import type { CommandDetail, CommandSummary } from '../types'

const SUGGESTED_COMMANDS = [
  "Analyze today's Indian stock market.",
  'Analyze NIFTY 50 and BANK NIFTY.',
  'Find five sectors showing unusual strength.',
  "Generate today's market report.",
  'Create a PowerPoint presentation.',
  "Create a 10-minute YouTube video about today's market.",
  'Create three YouTube Shorts.',
  "Compare yesterday's predictions with actual results.",
  "Prepare tomorrow's market analysis video.",
  'Run the complete daily workflow.',
]

export default function CommandCenterPage() {
  const [text, setText] = useState(SUGGESTED_COMMANDS[0])
  const [active, setActive] = useState<CommandDetail | null>(null)
  const [history, setHistory] = useState<CommandSummary[]>([])
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [live, setLive] = useState(false)

  const runningAgents = useMemo(
    () => active?.steps.filter((step) => step.status === 'Running').map((step) => step.title) ?? [],
    [active],
  )

  async function loadHistory() {
    setHistory(await getCommandHistory(12))
  }

  useEffect(() => {
    loadHistory().catch(() => undefined)

    const connection = new HubConnectionBuilder()
      .withUrl('/hubs/dashboard')
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build()

    connection.on('commandUpdated', (command: CommandDetail) => {
      setActive((prev) => (prev && prev.id !== command.id ? prev : command))
      if (command.status.startsWith('Completed') || command.status === 'Failed' || command.status === 'Cancelled') {
        void loadHistory()
      }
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

  async function onSubmit(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    setError(null)
    try {
      setActive(await submitCommand(text.trim()))
      await loadHistory()
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Command submission failed.')
    } finally {
      setBusy(false)
    }
  }

  async function onApprove() {
    if (!active) return
    setBusy(true)
    setError(null)
    try {
      setActive(await approveCommand(active.id))
      await loadHistory()
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Approval failed.')
    } finally {
      setBusy(false)
    }
  }

  async function onCancel() {
    if (!active) return
    setBusy(true)
    setError(null)
    try {
      setActive(await cancelCommand(active.id))
      await loadHistory()
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Cancel failed.')
    } finally {
      setBusy(false)
    }
  }

  const videoArtifact = active?.artifacts.find(
    (item) =>
      item.fileName.includes('video') ||
      item.fileName.includes('script') ||
      item.artifactType === 'Script' ||
      item.artifactType === 'Video',
  )

  return (
    <>
      <header className="hero">
        <div>
          <p className="eyebrow">Daily operations</p>
          <h1>AI Command Center</h1>
          <p className="lede">
            Type natural-language instructions. The API classifies intent, builds an execution plan, runs the workflow
            after approval, and persists artifacts to SQL Server and storage.
          </p>
        </div>
        <div className="hero-actions">
          <span className={live ? 'pill pill-healthy' : 'pill pill-degraded'}>
            {live ? 'SignalR live' : 'SignalR offline'}
          </span>
        </div>
      </header>

      {error ? <p className="error">{error}</p> : null}

      <section className="grid">
        <article className="card">
          <h2>Command input</h2>
          <form onSubmit={(event) => void onSubmit(event)} className="stack">
            <label htmlFor="command-text">Natural-language command</label>
            <textarea
              id="command-text"
              rows={4}
              value={text}
              onChange={(event) => setText(event.target.value)}
            />
            <button type="submit" disabled={busy}>
              {busy ? 'Submitting…' : 'Submit command'}
            </button>
          </form>
          <h3>Suggested commands</h3>
          <div className="suggestions">
            {SUGGESTED_COMMANDS.map((sample) => (
              <button key={sample} type="button" className="suggestion" onClick={() => setText(sample)} disabled={busy}>
                {sample}
              </button>
            ))}
          </div>
        </article>

        <article className="card">
          <h2>Execution status</h2>
          {active ? (
            <div className="stack">
              <p>
                <span className="pill pill-degraded">{active.status}</span>
              </p>
              <p>
                Progress: <strong>{active.progressPercent}%</strong>
              </p>
              <p>Current task: {active.currentTask ?? '—'}</p>
              {runningAgents.length > 0 ? (
                <p>Running agents: {runningAgents.join(', ')}</p>
              ) : (
                <p className="muted">Running agents: none</p>
              )}
              {active.errorMessage ? <p className="error">{active.errorMessage}</p> : null}
              <div className="row">
                <button type="button" disabled={busy || !active.canApprove} onClick={() => void onApprove()}>
                  Approve plan
                </button>
                <button type="button" disabled={busy || !active.canCancel} onClick={() => void onCancel()}>
                  Cancel
                </button>
              </div>
            </div>
          ) : (
            <p className="muted">Submit a command to generate a plan and execution record.</p>
          )}
        </article>
      </section>

      {active ? (
        <>
          <section className="card">
            <h2>Classification</h2>
            <p className="muted">{active.classification.summary}</p>
            <ul className="facts">
              <li>Primary intent: {active.classification.primaryIntent}</li>
              <li>Intents: {active.classification.detectedIntents.join(', ')}</li>
              <li>Regions: {active.classification.regions.join(', ') || '—'}</li>
              <li>Symbols: {active.classification.symbols.join(', ') || '—'}</li>
            </ul>
          </section>

          <section className="grid">
            <article className="card">
              <h2>Execution plan</h2>
              <ol className="plan-list">
                {active.planPreview.map((step) => (
                  <li key={step.stepKey}>
                    <strong>{step.title}</strong>
                    <p className="muted">{step.description}</p>
                  </li>
                ))}
              </ol>
            </article>

            <article className="card">
              <h2>Step progress</h2>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Step</th>
                      <th>Status</th>
                      <th>Log</th>
                    </tr>
                  </thead>
                  <tbody>
                    {active.steps.map((step) => (
                      <tr key={step.stepKey}>
                        <td>{step.title}</td>
                        <td>{step.status}</td>
                        <td>{step.logOutput ?? step.errorMessage ?? '—'}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </article>
          </section>

          <section className="grid">
            <article className="card">
              <h2>Execution logs</h2>
              <pre className="log-pane">{active.executionLog.join('\n')}</pre>
            </article>

            <article className="card">
              <h2>Completed artifacts</h2>
              {active.artifacts.length === 0 ? (
                <p className="muted">Artifacts appear as each workflow step completes.</p>
              ) : (
                <ul className="facts">
                  {active.artifacts.map((artifact) => (
                    <li key={artifact.id}>
                      <a href={artifact.downloadUrl ?? '#'} download={artifact.fileName}>
                        {artifact.artifactType}: {artifact.fileName}
                      </a>{' '}
                      ({artifact.sizeBytes} bytes)
                    </li>
                  ))}
                </ul>
              )}
              {videoArtifact ? (
                <div className="preview">
                  <h3>Video / script preview</h3>
                  <p className="muted">
                    {videoArtifact.fileName} — open the download to review script/storyboard content. Rendering stays
                    blocked without FFmpeg and approval.
                  </p>
                </div>
              ) : null}
            </article>
          </section>
        </>
      ) : null}

      <section className="card">
        <h2>Command history</h2>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>When</th>
                <th>Command</th>
                <th>Intent</th>
                <th>Status</th>
                <th>Progress</th>
              </tr>
            </thead>
            <tbody>
              {history.map((row) => (
                <tr key={row.id}>
                  <td>{new Date(row.createdAtUtc).toLocaleString()}</td>
                  <td>{row.rawText}</td>
                  <td>{row.primaryIntent}</td>
                  <td>{row.status}</td>
                  <td>{row.progressPercent}%</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>
    </>
  )
}