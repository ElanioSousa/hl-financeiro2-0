import type { AccountType, ContactType, PaymentMethod, TenantRole, TitleStatus } from '../types/api'

const brlFormatter = new Intl.NumberFormat('pt-BR', {
  style: 'currency',
  currency: 'BRL',
})

export function formatCurrency(value: number): string {
  return brlFormatter.format(value)
}

export function formatDateBR(isoDate: string): string {
  if (!isoDate) return '-'
  const [year, month, day] = isoDate.slice(0, 10).split('-')
  if (!year || !month || !day) return isoDate
  return `${day}/${month}/${year}`
}

export function todayIsoDate(): string {
  const now = new Date()
  const y = now.getFullYear()
  const m = String(now.getMonth() + 1).padStart(2, '0')
  const d = String(now.getDate()).padStart(2, '0')
  return `${y}-${m}-${d}`
}

export function currentMonthRange(): { startDate: string; endDate: string } {
  const now = new Date()
  const y = now.getFullYear()
  const m = now.getMonth()
  const first = new Date(y, m, 1)
  const last = new Date(y, m + 1, 0)
  const fmt = (dt: Date) =>
    `${dt.getFullYear()}-${String(dt.getMonth() + 1).padStart(2, '0')}-${String(dt.getDate()).padStart(2, '0')}`
  return { startDate: fmt(first), endDate: fmt(last) }
}

export const roleLabels: Record<TenantRole, string> = {
  1: 'Proprietário',
  2: 'Administrador',
  3: 'Operador',
  4: 'Visualizador',
}

export const accountTypeLabels: Record<AccountType, string> = {
  1: 'Conta Corrente',
  2: 'Dinheiro em Caixa',
  3: 'Poupança',
  4: 'Outra',
}

export const contactTypeLabels: Record<ContactType, string> = {
  1: 'Cliente',
  2: 'Fornecedor',
  3: 'Cliente e Fornecedor',
}

export const titleStatusLabels: Record<TitleStatus, string> = {
  1: 'Pendente',
  2: 'Parcialmente pago',
  3: 'Pago',
  4: 'Vencido',
  5: 'Cancelado',
}

export const paymentMethodLabels: Record<PaymentMethod, string> = {
  1: 'Dinheiro',
  2: 'Pix',
  3: 'Transferência Bancária',
  4: 'Cartão de Débito',
  5: 'Cartão de Crédito',
  6: 'Boleto',
  7: 'Outro',
}
