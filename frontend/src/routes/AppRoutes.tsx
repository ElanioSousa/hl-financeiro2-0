import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { useAuth } from '../contexts/AuthContext'
import { AppLayout } from '../layouts/AppLayout'
import { LoadingState } from '../components/ui/States'
import { ForgotPasswordPage, LoginPage, RegisterPage } from '../features/auth/AuthPages'
import { DashboardPage } from '../features/dashboard/DashboardPage'
import { TitlesPage } from '../features/titles/TitlesPage'
import { FinancialAccountsPage } from '../features/accounts/FinancialAccountsPage'
import { TransactionsPage } from '../features/accounts/TransactionsPage'
import { CategoriesPage } from '../features/categories/CategoriesPage'
import { ContactsPage } from '../features/contacts/ContactsPage'
import { ReportsPage } from '../features/reports/ReportsPage'
import { CompanyPage } from '../features/tenants/CompanyPage'

function ProtectedRoute({ children }: { children: React.ReactNode }) {
  const { isAuthenticated, isLoading } = useAuth()
  if (isLoading) {
    return (
      <div className="flex min-h-screen items-center justify-center bg-slate-50">
        <LoadingState message="Carregando sessão..." />
      </div>
    )
  }
  if (!isAuthenticated) {
    return <Navigate to="/login" replace />
  }
  return <>{children}</>
}

export function AppRoutes() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/cadastro" element={<RegisterPage />} />
        <Route path="/recuperar-senha" element={<ForgotPasswordPage />} />

        <Route
          element={
            <ProtectedRoute>
              <AppLayout />
            </ProtectedRoute>
          }
        >
          <Route path="/" element={<DashboardPage />} />
          <Route path="/contas-a-pagar" element={<TitlesPage titleType={1} />} />
          <Route path="/contas-a-receber" element={<TitlesPage titleType={2} />} />
          <Route path="/contas-financeiras" element={<FinancialAccountsPage />} />
          <Route path="/movimentacoes" element={<TransactionsPage />} />
          <Route path="/categorias" element={<CategoriesPage />} />
          <Route path="/clientes-fornecedores" element={<ContactsPage />} />
          <Route path="/relatorios" element={<ReportsPage />} />
          <Route path="/empresa" element={<CompanyPage />} />
        </Route>

        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </BrowserRouter>
  )
}
