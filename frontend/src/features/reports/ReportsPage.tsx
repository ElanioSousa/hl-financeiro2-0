import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Download } from 'lucide-react'
import { apiDownloadCsv, apiRequest } from '../../services/apiClient'
import { useAuth } from '../../contexts/AuthContext'
import type {
  CashFlowPoint,
  CategoryReportItem,
  IncomeStatement,
  PendingTitleReportItem,
} from '../../types/api'
import { currentMonthRange, formatCurrency, formatDateBR } from '../../utils/format'
import { Card, CardContent, CardHeader } from '../../components/ui/Card'
import { Button } from '../../components/ui/Button'
import { InputField, SelectField } from '../../components/ui/FormFields'
import { LoadingState } from '../../components/ui/States'
import { Badge } from '../../components/ui/Badge'

type ReportTab = 'cash-flow' | 'categories' | 'pending' | 'income-statement'

export function ReportsPage() {
  const { activeTenant } = useAuth()
  const defaults = currentMonthRange()

  const [tab, setTab] = useState<ReportTab>('cash-flow')
  const [startDate, setStartDate] = useState(defaults.startDate)
  const [endDate, setEndDate] = useState(defaults.endDate)
  const [cashFlowMode, setCashFlowMode] = useState<'realized' | 'projected'>('realized')
  const [onlyOverdue, setOnlyOverdue] = useState(false)

  const cashFlowQuery = useQuery({
    queryKey: ['report-cash-flow', activeTenant?.id, startDate, endDate, cashFlowMode],
    queryFn: () =>
      apiRequest<CashFlowPoint[]>(`/reports/cash-flow?startDate=${startDate}&endDate=${endDate}&mode=${cashFlowMode}`),
    enabled: Boolean(activeTenant && tab === 'cash-flow'),
  })

  const categoriesQuery = useQuery({
    queryKey: ['report-categories', activeTenant?.id, startDate, endDate],
    queryFn: () =>
      apiRequest<CategoryReportItem[]>(`/reports/by-category?startDate=${startDate}&endDate=${endDate}`),
    enabled: Boolean(activeTenant && tab === 'categories'),
  })

  const pendingQuery = useQuery({
    queryKey: ['report-pending', activeTenant?.id, onlyOverdue],
    queryFn: () => apiRequest<PendingTitleReportItem[]>(`/reports/pending-titles?onlyOverdue=${onlyOverdue}`),
    enabled: Boolean(activeTenant && tab === 'pending'),
  })

  const dreQuery = useQuery({
    queryKey: ['report-dre', activeTenant?.id, startDate, endDate],
    queryFn: () => apiRequest<IncomeStatement>(`/reports/income-statement?startDate=${startDate}&endDate=${endDate}`),
    enabled: Boolean(activeTenant && tab === 'income-statement'),
  })

  const tabs: { id: ReportTab; label: string }[] = [
    { id: 'cash-flow', label: 'Fluxo de Caixa' },
    { id: 'categories', label: 'Por Categoria' },
    { id: 'pending', label: 'Pendentes e Vencidas' },
    { id: 'income-statement', label: 'Resultado Gerencial' },
  ]

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-xl font-bold text-nex-dark">Relatórios Gerenciais</h1>
          <p className="mt-1 text-sm text-slate-500">Análise financeira por período com exportação.</p>
        </div>

        {tab === 'cash-flow' && (
          <Button
            variant="secondary"
            onClick={() =>
              apiDownloadCsv(
                `/reports/export?startDate=${startDate}&endDate=${endDate}&mode=${cashFlowMode}`,
                `fluxo-caixa-${cashFlowMode}-${startDate}.csv`,
              )
            }
          >
            <Download className="h-4 w-4" />
            Exportar CSV
          </Button>
        )}
      </div>

      <div className="flex flex-wrap gap-2 border-b border-slate-200 pb-3">
        {tabs.map((t) => (
          <button
            key={t.id}
            type="button"
            onClick={() => setTab(t.id)}
            className={`rounded-md px-3.5 py-2 text-sm font-medium transition-colors ${
              tab === t.id
                ? 'bg-hl-blue text-white'
                : 'bg-white text-slate-600 border border-slate-200 hover:bg-slate-50'
            }`}
          >
            {t.label}
          </button>
        ))}
      </div>

      {tab !== 'pending' && (
        <Card>
          <CardContent className="grid gap-4 sm:grid-cols-3">
            <InputField label="Data Inicial" type="date" value={startDate} onChange={(e) => setStartDate(e.target.value)} />
            <InputField label="Data Final" type="date" value={endDate} onChange={(e) => setEndDate(e.target.value)} />
            {tab === 'cash-flow' && (
              <SelectField label="Visão" value={cashFlowMode} onChange={(e) => setCashFlowMode(e.target.value as 'realized' | 'projected')}>
                <option value="realized">Realizado (Caixa)</option>
                <option value="projected">Projetado (Vencimentos)</option>
              </SelectField>
            )}
          </CardContent>
        </Card>
      )}

      {tab === 'cash-flow' && (
        <Card>
          <CardHeader title={cashFlowMode === 'realized' ? 'Fluxo de Caixa Realizado' : 'Fluxo de Caixa Projetado'} />
          <CardContent>
            {cashFlowQuery.isLoading ? (
              <LoadingState />
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-left text-sm">
                  <thead className="border-b border-slate-200 text-xs uppercase text-slate-500">
                    <tr>
                      <th className="py-2.5 pr-4">Data</th>
                      <th className="py-2.5 pr-4 text-right">Entradas</th>
                      <th className="py-2.5 pr-4 text-right">Saídas</th>
                      <th className="py-2.5 text-right">Saldo do Dia</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {(cashFlowQuery.data ?? []).map((p) => (
                      <tr key={p.date}>
                        <td className="py-2.5 pr-4">{formatDateBR(p.date)}</td>
                        <td className="py-2.5 pr-4 text-right font-medium text-emerald-700">{formatCurrency(p.inflows)}</td>
                        <td className="py-2.5 pr-4 text-right font-medium text-red-600">{formatCurrency(p.outflows)}</td>
                        <td className={`py-2.5 text-right font-semibold ${p.netFlow >= 0 ? 'text-nex-dark' : 'text-red-600'}`}>
                          {formatCurrency(p.netFlow)}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </CardContent>
        </Card>
      )}

      {tab === 'categories' && (
        <Card>
          <CardHeader title="Receitas e Despesas por Categoria" />
          <CardContent>
            {categoriesQuery.isLoading ? (
              <LoadingState />
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-left text-sm">
                  <thead className="border-b border-slate-200 text-xs uppercase text-slate-500">
                    <tr>
                      <th className="py-2.5 pr-4">Categoria</th>
                      <th className="py-2.5 pr-4">Tipo</th>
                      <th className="py-2.5 pr-4 text-right">Previsto</th>
                      <th className="py-2.5 text-right">Realizado</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {(categoriesQuery.data ?? []).map((c) => (
                      <tr key={c.categoryId}>
                        <td className="py-2.5 pr-4 font-medium text-nex-dark">{c.categoryName}</td>
                        <td className="py-2.5 pr-4">
                          <Badge tone={c.type === 1 ? 'green' : 'red'}>{c.type === 1 ? 'Receita' : 'Despesa'}</Badge>
                        </td>
                        <td className="py-2.5 pr-4 text-right text-slate-600">{formatCurrency(c.predictedAmount)}</td>
                        <td className="py-2.5 text-right font-semibold text-nex-dark">{formatCurrency(c.realizedAmount)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </CardContent>
        </Card>
      )}

      {tab === 'pending' && (
        <Card>
          <CardHeader
            title="Contas Pendentes e Vencidas"
            action={
              <label className="flex items-center gap-2 text-xs font-medium text-slate-700">
                <input type="checkbox" checked={onlyOverdue} onChange={(e) => setOnlyOverdue(e.target.checked)} />
                Mostrar apenas vencidas
              </label>
            }
          />
          <CardContent>
            {pendingQuery.isLoading ? (
              <LoadingState />
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-left text-sm">
                  <thead className="border-b border-slate-200 text-xs uppercase text-slate-500">
                    <tr>
                      <th className="py-2.5 pr-4">Vencimento</th>
                      <th className="py-2.5 pr-4">Tipo</th>
                      <th className="py-2.5 pr-4">Descrição</th>
                      <th className="py-2.5 pr-4">Categoria</th>
                      <th className="py-2.5 text-right">Saldo Pendente</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {(pendingQuery.data ?? []).map((p) => (
                      <tr key={p.id}>
                        <td className="py-2.5 pr-4">
                          <span className={p.isOverdue ? 'font-semibold text-red-600' : 'text-slate-600'}>
                            {formatDateBR(p.dueDate)}
                          </span>
                        </td>
                        <td className="py-2.5 pr-4">
                          <Badge tone={p.titleType === 2 ? 'green' : 'amber'}>
                            {p.titleType === 2 ? 'A Receber' : 'A Pagar'}
                          </Badge>
                        </td>
                        <td className="py-2.5 pr-4 font-medium text-nex-dark">{p.description}</td>
                        <td className="py-2.5 pr-4 text-slate-600">{p.categoryName}</td>
                        <td className="py-2.5 text-right font-semibold text-nex-dark">{formatCurrency(p.remainingAmount)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </CardContent>
        </Card>
      )}

      {tab === 'income-statement' && (
        <Card>
          <CardHeader title="Resultado Gerencial (Competência vs. Caixa)" />
          <CardContent>
            {dreQuery.isLoading || !dreQuery.data ? (
              <LoadingState />
            ) : (
              <div className="grid gap-6 sm:grid-cols-2">
                <div className="rounded-md border border-slate-200 p-4 space-y-2">
                  <h4 className="text-xs font-semibold uppercase tracking-wider text-slate-500">Regime de Competência (Emissão)</h4>
                  <div className="flex justify-between text-sm">
                    <span>Receitas faturadas</span>
                    <strong className="text-emerald-700">{formatCurrency(dreQuery.data.accrualIncome)}</strong>
                  </div>
                  <div className="flex justify-between text-sm">
                    <span>Despesas lançadas</span>
                    <strong className="text-red-600">{formatCurrency(dreQuery.data.accrualExpense)}</strong>
                  </div>
                  <div className="flex justify-between border-t border-slate-200 pt-2 text-base font-bold">
                    <span>Resultado</span>
                    <span>{formatCurrency(dreQuery.data.accrualResult)}</span>
                  </div>
                </div>

                <div className="rounded-md border border-slate-200 p-4 space-y-2">
                  <h4 className="text-xs font-semibold uppercase tracking-wider text-slate-500">Regime de Caixa (Baixas Efetivas)</h4>
                  <div className="flex justify-between text-sm">
                    <span>Receitas recebidas</span>
                    <strong className="text-emerald-700">{formatCurrency(dreQuery.data.cashIncome)}</strong>
                  </div>
                  <div className="flex justify-between text-sm">
                    <span>Despesas pagas</span>
                    <strong className="text-red-600">{formatCurrency(dreQuery.data.cashExpense)}</strong>
                  </div>
                  <div className="flex justify-between border-t border-slate-200 pt-2 text-base font-bold">
                    <span>Resultado</span>
                    <span>{formatCurrency(dreQuery.data.cashResult)}</span>
                  </div>
                </div>
              </div>
            )}
          </CardContent>
        </Card>
      )}
    </div>
  )
}
