export type NavItem = {
  id: string
  label: string
  path: string
  description: string
}

export const navigation: NavItem[] = [
  {
    id: 'overview',
    label: 'Overview',
    path: '/',
    description: 'Live platform health, safety policy, and module status.',
  },
  {
    id: 'command-center',
    label: 'AI Command Center',
    path: '/command-center',
    description: 'Orchestrate agents and guarded research workflows.',
  },
  {
    id: 'market-dashboard',
    label: 'Market Dashboard',
    path: '/market-dashboard',
    description: 'Authorized quotes and market snapshots after data providers connect.',
  },
  {
    id: 'market-research',
    label: 'Market Research',
    path: '/market-research',
    description: 'Evidence-based research packets and citations.',
  },
  {
    id: 'prediction-center',
    label: 'Prediction Center',
    path: '/prediction-center',
    description: 'Model-backed forecasts with provenance — never invented prices.',
  },
  {
    id: 'reports',
    label: 'Reports',
    path: '/reports',
    description: 'Generated research reports stored under storage/reports.',
  },
  {
    id: 'presentations',
    label: 'Presentations',
    path: '/presentations',
    description: 'Deck assembly and review before export.',
  },
  {
    id: 'video-studio',
    label: 'Video Studio',
    path: '/video-studio',
    description: 'Scripts, voice-over, and FFmpeg assembly pipeline.',
  },
  {
    id: 'youtube-studio',
    label: 'YouTube Studio',
    path: '/youtube-studio',
    description: 'Upload preparation with explicit human approval gates.',
  },
  {
    id: 'ai-agents',
    label: 'AI Agents',
    path: '/ai-agents',
    description: 'Specialist agents operating under safety guards.',
  },
  {
    id: 'scheduler',
    label: 'Scheduler',
    path: '/scheduler',
    description: 'Hangfire jobs and recurring research tasks.',
  },
  {
    id: 'performance-analytics',
    label: 'Performance Analytics',
    path: '/performance-analytics',
    description: 'Channel and research performance metrics.',
  },
  {
    id: 'settings',
    label: 'Settings',
    path: '/settings',
    description: 'Platform configuration and integrations.',
  },
  {
    id: 'system-logs',
    label: 'System Logs',
    path: '/system-logs',
    description: 'Audit trail of API and dashboard actions.',
  },
]