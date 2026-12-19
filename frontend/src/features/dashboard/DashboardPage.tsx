import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import {
  Wallet,
  TrendingUp,
  TrendingDown,
  Scale,
  AlertCircle,
  Clock,
} from 'lucide-react'
import { apiRequest } from '../../services/apiClient'
import { useAuth } from '../../contexts/AuthContext'
import type { DashboardSummary } from '../../types/api'
import { currentMonthRange, formatCurrency, formatDateBR } from '../../utils/format'
import { Card, CardContent, CardHeader } from '../../components/ui/Card'
import { InputField } from '../../components/ui/FormFields'
import { LoadingState } from '../../components/ui/States'

export function DashboardPage() {
  const { activeTenant } = useAuth()
  const defaults = currentMonthRange()
  const [startDate, setStartDate] = useState(defaults.startDate)
  const [endDate, setEndDate] = useState(defaults.endDate)

  const summaryQuery = useQuery({
    queryKey: ['dashboard-summary', activeTenant?.id, startDate, endDate],
    queryFn: () =>
      apiRequest<DashboardSummary>(`/dashboard/summary?startDate=${startDate}&endDate=${endDate}`),
    enabled: Boolean(activeTenant),
  })

  const data = summaryQuery.data
  const maxBar = data
    ? Math.max(1, ...data.cashFlowSeries.flatMap((p) => [p.inflows, p.outflows]))
    : 1

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-xl font-bold text-nex-dark">Dashboard Financeiro</h1>
          <p className="mt-1 text-sm text-slate-500">
            Visão consolidada entre valores realizados (caixa) e valores previstos.
          </p>
        </div>

        <div className="flex flex-wrap gap-3">
          <InputField label="Início" type="date" value={startDate} onChange={(e) => setStartDate(e.target.value)} />
          <InputField label="Fim" type="date" value={endDate} onChange={(e) => setEndDate(e.target.value)} />
        </div>
      </div>

      {summaryQuery.isLoading || !data ? (
        <LoadingState message="Calculando indicadores financeiros..." />
      ) : (
        <>
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
            <Card className="border-l-4 border-l-hl-blue">
              <CardContent className="flex items-start justify-between">
                <div>
                  <span className="text-xs font-medium text-slate-500">Saldo Disponível (Contas)</span>
                  <p className="mt-1 text-2xl font-bold text-nex-dark">{formatCurrency(data.availableBalance)}</p>
                  <span className="mt-1 block text-[11px] text-slate-400">Dinheiro efetivo em caixa e bancos</span>
                </div>
                <div className="rounded-md bg-hl-blue-soft p-2 text-hl-blue">
                  <Wallet className="h-5 w-5" />
                </div>
              </CardContent>
            </Card>

            <Card className="border-l-4 border-l-emerald-600">
              <CardContent className="flex items-start justify-between">
                <div>
                  <span className="text-xs font-medium text-slate-500">Receitas Recebidas (Realizado)</span>
                  <p className="mt-1 text-2xl font-bold text-emerald-700">{formatCurrency(data.realizedIncome)}</p>
                  <span className="mt-1 block text-[11px] text-slate-400">
                    Previsto no período: {formatCurrency(data.predictedIncome)}
                  </span>
                </div>
                <div className="rounded-md bg-emerald-50 p-2 text-emerald-700">
                  <TrendingUp className="h-5 w-5" />
                </div>
              </CardContent>
            </Card>

            <Card className="border-l-4 border-l-red-600">
              <CardContent className="flex items-start justify-between">
                <div>
                  <span className="text-xs font-medium text-slate-500">Despesas Pagas (Realizado)</span>
                  <p className="mt-1 text-2xl font-bold text-red-600">{formatCurrency(data.realizedExpense)}</p>
                  <span className="mt-1 block text-[11px] text-slate-400">
                    Previsto no período: {formatCurrency(data.predictedExpense)}
                  </span>
                </div>
                <div className="rounded-md bg-red-50 p-2 text-red-600">
                  <TrendingDown className="h-5 w-5" />
                </div>
              </CardContent>
            </Card>

            <Card className="border-l-4 border-l-hl-cyan">
              <CardContent className="flex items-start justify-between">
                <div>
                  <span className="text-xs font-medium text-slate-500">Resultado do Período (Caixa)</span>
                  <p className={`mt-1 text-2xl font-bold ${data.periodResult >= 0 ? 'text-emerald-700' : 'text-red-600'}`}>
                    {formatCurrency(data.periodResult)}
                  </p>
                  <span className="mt-1 block text-[11px] text-slate-400">Recebimentos menos pagamentos</span>
                </div>
                <div className="rounded-md bg-hl-cyan-soft p-2 text-hl-cyan-text">
                  <Scale className="h-5 w-5" />
                </div>
              </CardContent>
            </Card>
          </div>

          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
            <Card>
              <CardContent className="flex items-center justify-between">
                <div>
                  <span className="text-xs text-slate-500">Total a Receber (Aberto)</span>
                  <p className="mt-1 text-lg font-bold text-nex-dark">{formatCurrency(data.receivablePendingTotal)}</p>
                </div>
                <Clock className="h-4 w-4 text-hl-blue" />
              </CardContent>
            </Card>
            <Card>
              <CardContent className="flex items-center justify-between">
                <div>
                  <span className="text-xs text-slate-500">Total a Pagar (Aberto)</span>
                  <p className="mt-1 text-lg font-bold text-nex-dark">{formatCurrency(data.payablePendingTotal)}</p>
                </div>
                <Clock className="h-4 w-4 text-amber-600" />
              </CardContent>
            </Card>
            <Card>
              <CardContent className="flex items-center justify-between">
                <div>
                  <span className="text-xs text-slate-500">A Receber Vencido</span>
                  <p className="mt-1 text-lg font-bold text-amber-700">{formatCurrency(data.overdueReceivableTotal)}</p>
                </div>
                <AlertCircle className="h-4 w-4 text-amber-600" />
              </CardContent>
            </Card>
            <Card>
              <CardContent className="flex items-center justify-between">
                <div>
                  <span className="text-xs text-slate-500">A Pagar Vencido</span>
                  <p className="mt-1 text-lg font-bold text-red-600">{formatCurrency(data.overduePayableTotal)}</p>
                </div>
                <AlertCircle className="h-4 w-4 text-red-600" />
              </CardContent>
            </Card>
          </div>

          <div className="grid gap-6 lg:grid-cols-2">
            <Card>
              <CardHeader
                title="Fluxo de Caixa Realizado"
                subtitle="Entradas (verde sólido) vs. Saídas (vermelho sólido)"
              />
              <CardContent>
                {data.cashFlowSeries.length === 0 ? (
                  <p className="py-12 text-center text-xs text-slate-500">
                    Nenhuma movimentação realizada no período selecionado.
                  </p>
                ) : (
                  <div className="space-y-3">
                    <div className="flex items-end gap-3 overflow-x-auto pb-2" style={{ minHeight: 190 }}>
                      {data.cashFlowSeries.map((point) => {
                        const inHeight = Math.max(4, Math.round((point.inflows / maxBar) * 140))
                        const outHeight = Math.max(4, Math.round((point.outflows / maxBar) * 140))
                        return (
                          <div key={point.date} className="flex min-w-[54px] flex-1 flex-col items-center gap-1.5">
                            <div className="flex h-36 items-end gap-1">
                              <div
                                title={`Entradas: ${formatCurrency(point.inflows)}`}
                                style={{ height: `${point.inflows > 0 ? inHeight : 2}px` }}
                                className="w-4 rounded-t bg-emerald-600"
                              />
                              <div
                                title={`Saídas: ${formatCurrency(point.outflows)}`}
                                style={{ height: `${point.outflows > 0 ? outHeight : 2}px` }}
                                className="w-4 rounded-t bg-red-600"
                              />
                            </div>
                            <span className="text-[10px] text-slate-500">{formatDateBR(point.date).slice(0, 5)}</span>
                          </div>
                        )
                      })}
                    </div>
                  </div>
                )}
              </CardContent>
            </Card>

            <Card>
              <CardHeader title="Últimas Movimentações" subtitle="Registros mais recentes em caixa e bancos" />
              <CardContent>
                {data.recentTransactions.length === 0 ? (
                  <p className="py-12 text-center text-xs text-slate-500">
                    Sem movimentações registradas.
                  </p>
                ) : (
                  <div className="divide-y divide-slate-100">
                    {data.recentTransactions.map((tx) => (
                      <div key={tx.id} className="flex items-center justify-between gap-3 py-2.5 text-sm">
                        <div className="min-w-0">
                          <p className="truncate font-medium text-nex-dark">{tx.description}</p>
                          <p className="text-xs text-slate-500">
                            {formatDateBR(tx.transactionDate)} • {tx.accountName}
                          </p>
                        </div>
                        <span className={`shrink-0 font-semibold ${tx.transactionType === 1 ? 'text-emerald-700' : 'text-red-600'}`}>
                          {tx.transactionType === 1 ? '+' : '-'} {formatCurrency(tx.amount)}
                        </span>
                      </div>
                    ))}
                  </div>
                )}
              </CardContent>
            </Card>
          </div>
        </>
      )}
    </div>
  )
}
