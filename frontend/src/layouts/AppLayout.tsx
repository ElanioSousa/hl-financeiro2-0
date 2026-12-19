import { useState } from 'react'
import { NavLink, Outlet } from 'react-router-dom'
import {
  LayoutDashboard,
  ArrowDownCircle,
  ArrowUpCircle,
  Landmark,
  Tags,
  Users,
  BarChart3,
  Building2,
  Menu,
  X,
  LogOut,
  ArrowLeftRight,
} from 'lucide-react'
import { useAuth } from '../contexts/AuthContext'
import { roleLabels } from '../utils/format'

const navItems = [
  { to: '/', label: 'Dashboard', icon: LayoutDashboard },
  { to: '/contas-a-pagar', label: 'Contas a Pagar', icon: ArrowUpCircle },
  { to: '/contas-a-receber', label: 'Contas a Receber', icon: ArrowDownCircle },
  { to: '/contas-financeiras', label: 'Contas Financeiras', icon: Landmark },
  { to: '/movimentacoes', label: 'Movimentações', icon: ArrowLeftRight },
  { to: '/categorias', label: 'Categorias', icon: Tags },
  { to: '/clientes-fornecedores', label: 'Clientes e Fornecedores', icon: Users },
  { to: '/relatorios', label: 'Relatórios', icon: BarChart3 },
  { to: '/empresa', label: 'Empresa e Usuários', icon: Building2 },
]

export function AppLayout() {
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false)
  const { user, activeTenant, selectTenant, logout } = useAuth()

  const initials = (user?.fullName ?? 'HL')
    .split(' ')
    .slice(0, 2)
    .map((p) => p[0])
    .join('')
    .toUpperCase()

  const sidebarContent = (
    <div className="flex h-full flex-col bg-nex-dark text-slate-200">
      <div className="flex h-20 items-center justify-between border-b border-nex-dark-border bg-white px-4">
        <img
          src="/assets/logo-horizontal.png"
          alt="HL Soft — Inteligência para sua Gestão"
          className="h-12 w-auto object-contain"
        />
        <button
          type="button"
          onClick={() => setMobileMenuOpen(false)}
          className="rounded p-1 text-slate-500 hover:bg-slate-100 hover:text-nex-dark lg:hidden"
          aria-label="Fechar menu"
        >
          <X className="h-5 w-5" />
        </button>
      </div>

      <nav className="flex-1 space-y-1 overflow-y-auto px-3 py-4" aria-label="Navegação principal">
        {navItems.map((item) => {
          const Icon = item.icon
          return (
            <NavLink
              key={item.to}
              to={item.to}
              end={item.to === '/'}
              onClick={() => setMobileMenuOpen(false)}
              className={({ isActive }) =>
                `flex items-center gap-3 rounded-md px-3 py-2.5 text-sm font-medium transition-colors ${
                  isActive
                    ? 'bg-hl-blue text-white border-l-4 border-hl-cyan'
                    : 'text-slate-300 hover:bg-nex-dark-surface hover:text-white'
                }`
              }
            >
              <Icon className="h-4 w-4 shrink-0" />
              <span>{item.label}</span>
            </NavLink>
          )
        })}
      </nav>

      <div className="border-t border-nex-dark-border px-4 py-3 text-xs text-slate-400">
        <p className="font-medium text-slate-200">HL Finance MVP</p>
        <p className="mt-0.5 text-slate-400">Gestão Financeira Multi-Empresa</p>
      </div>
    </div>
  )

  return (
    <div className="flex min-h-screen bg-slate-50 text-nex-dark">
      <aside className="hidden w-64 shrink-0 lg:block">{sidebarContent}</aside>

      {mobileMenuOpen && (
        <div className="fixed inset-0 z-40 flex lg:hidden">
          <div
            className="fixed inset-0 bg-nex-dark/60"
            onClick={() => setMobileMenuOpen(false)}
            aria-hidden="true"
          />
          <aside className="relative z-50 w-64 shrink-0">{sidebarContent}</aside>
        </div>
      )}

      <div className="flex min-w-0 flex-1 flex-col">
        <header className="flex h-16 items-center justify-between gap-4 border-b border-slate-200 bg-white px-4 sm:px-6">
          <div className="flex items-center gap-3">
            <button
              type="button"
              onClick={() => setMobileMenuOpen(true)}
              className="rounded-md p-2 text-slate-600 hover:bg-slate-100 lg:hidden"
              aria-label="Abrir menu"
            >
              <Menu className="h-5 w-5" />
            </button>
            <div>
              <p className="text-[11px] font-medium uppercase tracking-wider text-slate-400">
                Empresa Ativa
              </p>
              {user && user.tenants.length > 0 ? (
                <select
                  aria-label="Selecionar empresa ativa"
                  value={activeTenant?.id ?? ''}
                  onChange={(e) => selectTenant(e.target.value)}
                  className="rounded border border-slate-200 bg-slate-50 px-2 py-1 text-sm font-semibold text-nex-dark focus:border-hl-blue focus:outline-none"
                >
                  {user.tenants.map((t) => (
                    <option key={t.id} value={t.id}>
                      {t.tradeName} ({roleLabels[t.role]})
                    </option>
                  ))}
                </select>
              ) : (
                <p className="text-sm font-semibold text-amber-700">Nenhuma empresa vinculada</p>
              )}
            </div>
          </div>

          <div className="flex items-center gap-3">
            <div className="hidden text-right sm:block">
              <p className="text-sm font-medium text-nex-dark">{user?.fullName}</p>
              <p className="text-xs text-slate-500">{user?.email}</p>
            </div>
            <div className="flex h-9 w-9 items-center justify-center rounded-full bg-hl-blue text-xs font-semibold text-white">
              {initials}
            </div>
            <button
              type="button"
              onClick={logout}
              title="Sair"
              aria-label="Sair"
              className="rounded-md p-2 text-slate-500 hover:bg-slate-100 hover:text-red-600"
            >
              <LogOut className="h-4 w-4" />
            </button>
          </div>
        </header>

        <main className="flex-1 p-4 sm:p-6">
          <Outlet />
        </main>
      </div>
    </div>
  )
}
