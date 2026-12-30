import { NavLink, Outlet } from 'react-router-dom'
import { navigation } from '../navigation'

export default function DashboardLayout() {
  return (
    <div className="shell">
      <aside className="sidebar">
        <div className="brand">
          <p className="eyebrow">MarketPulse</p>
          <strong>AI Dashboard</strong>
        </div>
        <nav className="nav">
          {navigation.map((item) => (
            <NavLink
              key={item.id}
              to={item.path}
              className={({ isActive }) => (isActive ? 'nav-link active' : 'nav-link')}
              end={item.path === '/'}
            >
              {item.label}
            </NavLink>
          ))}
        </nav>
      </aside>
      <main className="page">
        <Outlet />
      </main>
    </div>
  )
}