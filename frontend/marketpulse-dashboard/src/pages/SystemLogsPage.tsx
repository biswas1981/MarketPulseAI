import { useEffect, useState } from 'react'
import { getAudit } from '../api'
import type { AuditLogRecord } from '../types'

export default function SystemLogsPage() {
  const [audit, setAudit] = useState<AuditLogRecord[]>([])
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  async function load() {
    setBusy(true)
    setError(null)
    try {
      setAudit(await getAudit(50))
    } catch (err: unknown) {
      setError(err instanceof Error ? err.message : 'Unable to load audit log.')
    } finally {
      setBusy(false)
    }
  }

  useEffect(() => {
    void load()
  }, [])

  return (
    <>
      <header className="hero">
        <div>
          <p className="eyebrow">Compliance</p>
          <h1>System Logs</h1>
          <p className="lede">Audit trail persisted in SQL Server for API and dashboard actions.</p>
        </div>
        <div className="hero-actions">
          <button type="button" onClick={() => void load()} disabled={busy}>
            {busy ? 'Loading…' : 'Reload'}
          </button>
        </div>
      </header>

      {error ? <p className="error">{error}</p> : null}

      <section className="card">
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>When</th>
                <th>Actor</th>
                <th>Action</th>
                <th>Resource</th>
                <th>Result</th>
              </tr>
            </thead>
            <tbody>
              {audit.map((row) => (
                <tr key={row.id}>
                  <td>{new Date(row.occurredAtUtc).toLocaleString()}</td>
                  <td>{row.actor}</td>
                  <td>{row.action}</td>
                  <td>{row.resource}</td>
                  <td>{row.success ? 'ok' : 'failed'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>
    </>
  )
}