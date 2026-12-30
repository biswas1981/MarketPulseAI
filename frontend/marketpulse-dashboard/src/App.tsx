import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import DashboardLayout from './layout/DashboardLayout'
import { navigation } from './navigation'
import CommandCenterPage from './pages/CommandCenterPage'
import OverviewPage from './pages/OverviewPage'
import PlaceholderPage from './pages/PlaceholderPage'
import SystemLogsPage from './pages/SystemLogsPage'
import './App.css'

const placeholderRoutes = navigation.filter(
  (item) => item.id !== 'overview' && item.id !== 'system-logs' && item.id !== 'command-center',
)

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route element={<DashboardLayout />}>
          <Route index element={<OverviewPage />} />
          <Route path="command-center" element={<CommandCenterPage />} />
          <Route path="system-logs" element={<SystemLogsPage />} />
          {placeholderRoutes.map((item) => (
            <Route
              key={item.id}
              path={item.path.replace(/^\//, '')}
              element={<PlaceholderPage title={item.label} description={item.description} />}
            />
          ))}
          <Route path="*" element={<Navigate to="/" replace />} />
        </Route>
      </Routes>
    </BrowserRouter>
  )
}