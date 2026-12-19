import type { TitleStatus } from '../../types/api'
import { titleStatusLabels } from '../../utils/format'

type BadgeTone = 'neutral' | 'blue' | 'green' | 'amber' | 'red'

const toneClasses: Record<BadgeTone, string> = {
  neutral: 'bg-slate-100 text-slate-700 border-slate-200',
  blue: 'bg-hl-blue-soft text-hl-blue-text border-blue-200',
  green: 'bg-emerald-50 text-emerald-800 border-emerald-200',
  amber: 'bg-amber-50 text-amber-800 border-amber-200',
  red: 'bg-red-50 text-red-800 border-red-200',
}

export function Badge({ tone = 'neutral', children }: { tone?: BadgeTone; children: React.ReactNode }) {
  return (
    <span className={`inline-flex items-center rounded-full border px-2.5 py-0.5 text-xs font-medium ${toneClasses[tone]}`}>
      {children}
    </span>
  )
}

export function TitleStatusBadge({ status }: { status: TitleStatus }) {
  const toneMap: Record<TitleStatus, BadgeTone> = {
    1: 'amber',
    2: 'blue',
    3: 'green',
    4: 'red',
    5: 'neutral',
  }
  return <Badge tone={toneMap[status]}>{titleStatusLabels[status]}</Badge>
}
