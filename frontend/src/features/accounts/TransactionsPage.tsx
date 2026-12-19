import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { ArrowLeftRight } from 'lucide-react'
import { apiRequest } from '../../services/apiClient'
import { useAuth } from '../../contexts/AuthContext'
import type { FinancialAccount, TransactionItem } from '../../types/api'
import { currentMonthRange, formatCurrency, formatDateBR } from '../../utils/format'
import { Card, CardContent } from '../../components/ui/Card'
import { InputField, SelectField } from '../../components/ui/FormFields'
import { EmptyState, LoadingState } from '../../components/ui/States'
import { Badge } from '../../components/ui/Badge'

export function TransactionsPage() {
  const { activeTenant } = useAuth()
  const defaults = currentMonthRange()
  const [accountId, setAccountId] = useState('')
  const [startDate, setStartDate] = useState(defaults.startDate)
  const [endDate, setEndDate] = useState(defaults.endDate)

  const accountsQuery = useQuery({
    queryKey: ['financial-accounts', activeTenant?.id],
    queryFn: () => apiRequest<FinancialAccount[]>('/financial-accounts'),
    enabled: Boolean(activeTenant),
  })

  const txQuery = useQuery({
    queryKey: ['transactions', activeTenant?.id, accountId, startDate, endDate],
    queryFn: () => {
      const params = new URLSearchParams()
      if (accountId) params.set('accountId', accountId)
      if (startDate) params.set('startDate', startDate)
      if (endDate) params.set('endDate', endDate)
      return apiRequest<TransactionItem[]>(`/transactions?${params.toString()}`)
    },
    enabled: Boolean(activeTenant),
  })

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-xl font-bold text-nex-dark">Movimentações Financeiras</h1>
        <p className="mt-1 text-sm text-slate-500">
          Histórico auditável de entradas, saídas, transferências e estornos.
        </p>
      </div>

      <Card>
        <CardContent className="grid gap-4 sm:grid-cols-3">
          <SelectField label="Conta Financeira" value={accountId} onChange={(e) => setAccountId(e.target.value)}>
            <option value="">Todas as contas</option>
            {(accountsQuery.data ?? []).map((a) => (
              <option key={a.id} value={a.id}>{a.name}</option>
            ))}
          </SelectField>
          <InputField label="Data Inicial" type="date" value={startDate} onChange={(e) => setStartDate(e.target.value)} />
          <InputField label="Data Final" type="date" value={endDate} onChange={(e) => setEndDate(e.target.value)} />
        </CardContent>
      </Card>

      {txQuery.isLoading ? (
        <LoadingState message="Carregando movimentações..." />
      ) : (txQuery.data ?? []).length === 0 ? (
        <EmptyState
          icon={<ArrowLeftRight className="h-5 w-5" />}
          title="Nenhuma movimentação no período"
          description="As movimentações aparecem aqui após baixas de títulos, transferências ou ajustes."
        />
      ) : (
        <Card>
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="border-b border-slate-200 bg-slate-50 text-xs uppercase text-slate-500">
                <tr>
                  <th className="px-4 py-3">Data</th>
                  <th className="px-4 py-3">Conta</th>
                  <th className="px-4 py-3">Histórico</th>
                  <th className="px-4 py-3">Tipo</th>
                  <th className="px-4 py-3 text-right">Valor</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {(txQuery.data ?? []).map((tx) => (
                  <tr key={tx.id} className="hover:bg-slate-50">
                    <td className="px-4 py-3 text-xs text-slate-600">{formatDateBR(tx.transactionDate)}</td>
                    <td className="px-4 py-3 font-medium text-nex-dark">{tx.accountName}</td>
                    <td className="px-4 py-3 text-slate-700">{tx.description}</td>
                    <td className="px-4 py-3">
                      <Badge tone={tx.transactionType === 1 ? 'green' : 'red'}>
                        {tx.transactionType === 1 ? 'Entrada' : 'Saída'}
                      </Badge>
                    </td>
                    <td className={`px-4 py-3 text-right font-semibold ${tx.transactionType === 1 ? 'text-emerald-700' : 'text-red-600'}`}>
                      {tx.transactionType === 1 ? '+' : '-'} {formatCurrency(tx.amount)}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Card>
      )}
    </div>
  )
}
