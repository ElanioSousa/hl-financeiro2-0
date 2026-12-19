import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { zodResolver } from '@hookform/resolvers/zod'
import { Plus, CheckCircle, RotateCcw, Ban, Eye, ArrowDownCircle, ArrowUpCircle } from 'lucide-react'
import { apiRequest, type ApiError } from '../../services/apiClient'
import { useAuth } from '../../contexts/AuthContext'
import type {
  Category,
  Contact,
  FinancialAccount,
  FinancialTitle,
  PagedResult,
  TitleType,
} from '../../types/api'
import { formatCurrency, formatDateBR, paymentMethodLabels, todayIsoDate } from '../../utils/format'
import { Card, CardContent } from '../../components/ui/Card'
import { Button } from '../../components/ui/Button'
import { InputField, SelectField, TextareaField } from '../../components/ui/FormFields'
import { Modal } from '../../components/ui/Modal'
import { EmptyState, LoadingState } from '../../components/ui/States'
import { TitleStatusBadge } from '../../components/ui/Badge'
import { useToast } from '../../components/ui/Toast'

const createTitleSchema = z.object({
  description: z.string().min(2, 'Descrição obrigatória.'),
  contactId: z.string().optional(),
  categoryId: z.string().min(1, 'Selecione uma categoria.'),
  defaultAccountId: z.string().optional(),
  amount: z.coerce.number().positive('Valor deve ser maior que zero.'),
  issueDate: z.string().min(10),
  dueDate: z.string().min(10),
  mode: z.enum(['single', 'installments', 'recurrence']),
  installments: z.coerce.number().int().min(1).max(120).optional(),
  recurrenceFrequency: z.coerce.number().int().min(1).max(3).optional(),
  recurrenceOccurrences: z.coerce.number().int().min(2).max(60).optional(),
  notes: z.string().optional(),
})

type CreateTitleForm = z.infer<typeof createTitleSchema>

interface TitlesPageProps {
  titleType: TitleType
}

export function TitlesPage({ titleType }: TitlesPageProps) {
  const isPayable = titleType === 1
  const endpointBase = isPayable ? '/payables' : '/receivables'
  const pageTitle = isPayable ? 'Contas a Pagar' : 'Contas a Receber'
  const contactLabel = isPayable ? 'Fornecedor' : 'Cliente'
  const settleActionLabel = isPayable ? 'Pagar' : 'Receber'

  const { activeTenant } = useAuth()
  const { showSuccess, showError } = useToast()
  const queryClient = useQueryClient()

  const [page, setPage] = useState(1)
  const [search, setSearch] = useState('')
  const [statusFilter, setStatusFilter] = useState('')
  const [createOpen, setCreateOpen] = useState(false)
  const [settleTarget, setSettleTarget] = useState<FinancialTitle | null>(null)
  const [detailTarget, setDetailTarget] = useState<FinancialTitle | null>(null)

  const [settleAccountId, setSettleAccountId] = useState('')
  const [settleAmount, setSettleAmount] = useState('')
  const [settleDate, setSettleDate] = useState(todayIsoDate())
  const [settleMethod, setSettleMethod] = useState(2)
  const [settleNotes, setSettleNotes] = useState('')

  const [reverseReason, setReverseReason] = useState('')
  const [reversingId, setReversingId] = useState<string | null>(null)

  const titlesQuery = useQuery({
    queryKey: ['titles', endpointBase, activeTenant?.id, page, search, statusFilter],
    queryFn: () => {
      const params = new URLSearchParams({ page: String(page), pageSize: '15' })
      if (search) params.set('search', search)
      if (statusFilter) params.set('status', statusFilter)
      return apiRequest<PagedResult<FinancialTitle>>(`${endpointBase}?${params.toString()}`)
    },
    enabled: Boolean(activeTenant),
  })

  const categoriesQuery = useQuery({
    queryKey: ['categories', activeTenant?.id, isPayable ? 2 : 1],
    queryFn: () => apiRequest<Category[]>(`/categories?type=${isPayable ? 2 : 1}&isActive=true`),
    enabled: Boolean(activeTenant),
  })

  const contactsQuery = useQuery({
    queryKey: ['contacts', activeTenant?.id, isPayable ? 2 : 1],
    queryFn: () => apiRequest<Contact[]>(`/contacts?contactType=${isPayable ? 2 : 1}&isActive=true`),
    enabled: Boolean(activeTenant),
  })

  const accountsQuery = useQuery({
    queryKey: ['financial-accounts', activeTenant?.id, 'active'],
    queryFn: () => apiRequest<FinancialAccount[]>('/financial-accounts?isActive=true'),
    enabled: Boolean(activeTenant),
  })

  const form = useForm<CreateTitleForm>({
    resolver: zodResolver(createTitleSchema),
    defaultValues: {
      issueDate: todayIsoDate(),
      dueDate: todayIsoDate(),
      mode: 'single',
      installments: 2,
      recurrenceFrequency: 2,
      recurrenceOccurrences: 12,
    },
  })
  const selectedMode = form.watch('mode')

  const invalidateAll = () => {
    queryClient.invalidateQueries({ queryKey: ['titles'] })
    queryClient.invalidateQueries({ queryKey: ['financial-accounts'] })
    queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] })
    queryClient.invalidateQueries({ queryKey: ['transactions'] })
  }

  const createMutation = useMutation({
    mutationFn: (d: CreateTitleForm) =>
      apiRequest<FinancialTitle[]>(endpointBase, {
        method: 'POST',
        body: JSON.stringify({
          description: d.description,
          contactId: d.contactId || null,
          categoryId: d.categoryId,
          defaultAccountId: d.defaultAccountId || null,
          amount: d.amount,
          issueDate: d.issueDate,
          dueDate: d.dueDate,
          installments: d.mode === 'installments' ? d.installments ?? 1 : 1,
          recurrenceFrequency: d.mode === 'recurrence' ? d.recurrenceFrequency : null,
          recurrenceOccurrences: d.mode === 'recurrence' ? d.recurrenceOccurrences : null,
          notes: d.notes || null,
        }),
      }),
    onSuccess: (created) => {
      showSuccess(`${created.length} lançamento(s) cadastrado(s) com sucesso!`)
      setCreateOpen(false)
      form.reset({
        issueDate: todayIsoDate(),
        dueDate: todayIsoDate(),
        mode: 'single',
        installments: 2,
        recurrenceFrequency: 2,
        recurrenceOccurrences: 12,
      })
      invalidateAll()
    },
    onError: (err: ApiError) => showError(err.detail ?? err.title),
  })

  const settleMutation = useMutation({
    mutationFn: () =>
      apiRequest<FinancialTitle>(`${endpointBase}/${settleTarget!.id}/settlements`, {
        method: 'POST',
        headers: { 'Idempotency-Key': crypto.randomUUID() },
        body: JSON.stringify({
          financialAccountId: settleAccountId,
          amount: Number(settleAmount),
          settlementDate: settleDate,
          paymentMethod: settleMethod,
          notes: settleNotes || null,
        }),
      }),
    onSuccess: () => {
      showSuccess('Baixa registrada e saldo atualizado!')
      setSettleTarget(null)
      invalidateAll()
    },
    onError: (err: ApiError) => showError(err.detail ?? err.title),
  })

  const reverseMutation = useMutation({
    mutationFn: ({ titleId, settlementId }: { titleId: string; settlementId: string }) =>
      apiRequest<FinancialTitle>(`${endpointBase}/${titleId}/settlements/${settlementId}/reverse`, {
        method: 'POST',
        body: JSON.stringify({ reason: reverseReason }),
      }),
    onSuccess: (updated) => {
      showSuccess('Baixa estornada com rastreabilidade.')
      setReversingId(null)
      setReverseReason('')
      setDetailTarget(updated)
      invalidateAll()
    },
    onError: (err: ApiError) => showError(err.detail ?? err.title),
  })

  const cancelMutation = useMutation({
    mutationFn: (id: string) => apiRequest<FinancialTitle>(`${endpointBase}/${id}/cancel`, { method: 'POST' }),
    onSuccess: () => {
      showSuccess('Título cancelado.')
      setDetailTarget(null)
      invalidateAll()
    },
    onError: (err: ApiError) => showError(err.detail ?? err.title),
  })

  const openSettleModal = (t: FinancialTitle) => {
    setSettleTarget(t)
    setSettleAmount(String(t.remainingAmount))
    setSettleAccountId(t.defaultAccountId ?? accountsQuery.data?.[0]?.id ?? '')
    setSettleDate(todayIsoDate())
    setSettleMethod(2)
    setSettleNotes('')
  }

  const paged = titlesQuery.data
  const items = paged?.items ?? []
  const totalPages = paged ? Math.max(1, Math.ceil(paged.totalCount / paged.pageSize)) : 1

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-xl font-bold text-nex-dark">{pageTitle}</h1>
          <p className="mt-1 text-sm text-slate-500">
            {isPayable
              ? 'Gerencie despesas, vencimentos, parcelamentos e pagamentos.'
              : 'Gerencie receitas, clientes, parcelamentos e recebimentos.'}
          </p>
        </div>
        <Button variant="accent" onClick={() => setCreateOpen(true)}>
          <Plus className="h-4 w-4" />
          Novo Lançamento
        </Button>
      </div>

      <Card>
        <CardContent className="grid gap-4 sm:grid-cols-2">
          <InputField
            label="Buscar"
            placeholder={`Descrição ou ${contactLabel.toLowerCase()}...`}
            value={search}
            onChange={(e) => {
              setSearch(e.target.value)
              setPage(1)
            }}
          />
          <SelectField
            label="Status"
            value={statusFilter}
            onChange={(e) => {
              setStatusFilter(e.target.value)
              setPage(1)
            }}
          >
            <option value="">Todos</option>
            <option value="1">Pendente</option>
            <option value="2">Parcialmente pago</option>
            <option value="3">Pago</option>
            <option value="4">Vencido</option>
            <option value="5">Cancelado</option>
          </SelectField>
        </CardContent>
      </Card>

      {titlesQuery.isLoading ? (
        <LoadingState message={`Carregando ${pageTitle.toLowerCase()}...`} />
      ) : items.length === 0 ? (
        <EmptyState
          icon={isPayable ? <ArrowUpCircle className="h-5 w-5" /> : <ArrowDownCircle className="h-5 w-5" />}
          title="Nenhum lançamento encontrado"
          description="Cadastre seu primeiro lançamento para acompanhar vencimentos e fluxo de caixa."
          action={<Button variant="accent" onClick={() => setCreateOpen(true)}>Novo Lançamento</Button>}
        />
      ) : (
        <Card>
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="border-b border-slate-200 bg-slate-50 text-xs uppercase text-slate-500">
                <tr>
                  <th className="px-4 py-3">Vencimento</th>
                  <th className="px-4 py-3">Descrição</th>
                  <th className="px-4 py-3">{contactLabel}</th>
                  <th className="px-4 py-3">Categoria</th>
                  <th className="px-4 py-3 text-right">Valor</th>
                  <th className="px-4 py-3 text-right">Pendente</th>
                  <th className="px-4 py-3">Status</th>
                  <th className="px-4 py-3 text-right">Ações</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {items.map((t) => (
                  <tr key={t.id} className="hover:bg-slate-50">
                    <td className="px-4 py-3 text-xs font-medium text-slate-600">{formatDateBR(t.dueDate)}</td>
                    <td className="px-4 py-3 font-medium text-nex-dark">{t.description}</td>
                    <td className="px-4 py-3 text-slate-600">{t.contactName ?? '-'}</td>
                    <td className="px-4 py-3 text-slate-600">{t.categoryName}</td>
                    <td className="px-4 py-3 text-right font-medium text-nex-dark">{formatCurrency(t.amount)}</td>
                    <td className="px-4 py-3 text-right font-semibold text-slate-700">{formatCurrency(t.remainingAmount)}</td>
                    <td className="px-4 py-3"><TitleStatusBadge status={t.status} /></td>
                    <td className="px-4 py-3 text-right">
                      <div className="inline-flex items-center gap-1">
                        {t.status !== 3 && t.status !== 5 && (
                          <Button variant="accent" className="px-2.5 py-1 text-xs" onClick={() => openSettleModal(t)}>
                            <CheckCircle className="h-3.5 w-3.5" />
                            {settleActionLabel}
                          </Button>
                        )}
                        <Button variant="ghost" className="px-2 py-1 text-xs" onClick={() => setDetailTarget(t)}>
                          <Eye className="h-3.5 w-3.5" />
                          Detalhes
                        </Button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="flex items-center justify-between border-t border-slate-100 px-4 py-3 text-xs text-slate-500">
            <span>Total: {paged?.totalCount ?? 0} registro(s)</span>
            <div className="flex items-center gap-2">
              <Button variant="secondary" className="px-2.5 py-1 text-xs" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>
                Anterior
              </Button>
              <span>Página {page} de {totalPages}</span>
              <Button variant="secondary" className="px-2.5 py-1 text-xs" disabled={page >= totalPages} onClick={() => setPage((p) => p + 1)}>
                Próxima
              </Button>
            </div>
          </div>
        </Card>
      )}

      <Modal open={createOpen} title={`Novo Lançamento — ${pageTitle}`} onClose={() => setCreateOpen(false)} maxWidthClass="max-w-xl">
        <form onSubmit={form.handleSubmit((d) => createMutation.mutate(d))} className="space-y-4">
          <InputField label="Descrição" error={form.formState.errors.description?.message} {...form.register('description')} />

          <div className="grid gap-3 sm:grid-cols-2">
            <SelectField label="Categoria" error={form.formState.errors.categoryId?.message} {...form.register('categoryId')}>
              <option value="">Selecione...</option>
              {(categoriesQuery.data ?? []).map((c) => (
                <option key={c.id} value={c.id}>{c.name}</option>
              ))}
            </SelectField>

            <SelectField label={`${contactLabel} (opcional)`} {...form.register('contactId')}>
              <option value="">Nenhum</option>
              {(contactsQuery.data ?? []).map((c) => (
                <option key={c.id} value={c.id}>{c.name}</option>
              ))}
            </SelectField>
          </div>

          <div className="grid gap-3 sm:grid-cols-3">
            <InputField label="Valor Total (R$)" type="number" step="0.01" error={form.formState.errors.amount?.message} {...form.register('amount')} />
            <InputField label="Emissão" type="date" {...form.register('issueDate')} />
            <InputField label="1º Vencimento" type="date" {...form.register('dueDate')} />
          </div>

          <div className="grid gap-3 sm:grid-cols-2">
            <SelectField label="Condição" {...form.register('mode')}>
              <option value="single">À vista / Única</option>
              <option value="installments">Parcelado</option>
              <option value="recurrence">Recorrente</option>
            </SelectField>

            <SelectField label="Conta Padrão (opcional)" {...form.register('defaultAccountId')}>
              <option value="">Nenhuma</option>
              {(accountsQuery.data ?? []).map((a) => (
                <option key={a.id} value={a.id}>{a.name}</option>
              ))}
            </SelectField>
          </div>

          {selectedMode === 'installments' && (
            <InputField label="Número de parcelas (divide o valor total)" type="number" min={2} max={120} {...form.register('installments')} />
          )}

          {selectedMode === 'recurrence' && (
            <div className="grid gap-3 sm:grid-cols-2">
              <SelectField label="Frequência" {...form.register('recurrenceFrequency')}>
                <option value={1}>Semanal</option>
                <option value={2}>Mensal</option>
                <option value={3}>Anual</option>
              </SelectField>
              <InputField label="Quantidade de ocorrências" type="number" min={2} max={60} {...form.register('recurrenceOccurrences')} />
            </div>
          )}

          <TextareaField label="Observações" {...form.register('notes')} />

          <div className="flex justify-end gap-2">
            <Button type="button" variant="secondary" onClick={() => setCreateOpen(false)}>Cancelar</Button>
            <Button type="submit" variant="accent" disabled={createMutation.isPending}>
              {createMutation.isPending ? 'Salvando...' : 'Salvar Lançamento'}
            </Button>
          </div>
        </form>
      </Modal>

      <Modal open={Boolean(settleTarget)} title={`Registrar ${isPayable ? 'Pagamento' : 'Recebimento'}`} onClose={() => setSettleTarget(null)}>
        {settleTarget && (
          <form
            onSubmit={(e) => {
              e.preventDefault()
              settleMutation.mutate()
            }}
            className="space-y-4"
          >
            <div className="rounded-md bg-slate-50 p-3 text-xs text-slate-600">
              <p className="font-semibold text-nex-dark">{settleTarget.description}</p>
              <p className="mt-1">Saldo pendente: <strong>{formatCurrency(settleTarget.remainingAmount)}</strong></p>
            </div>

            <SelectField label="Conta Financeira" required value={settleAccountId} onChange={(e) => setSettleAccountId(e.target.value)}>
              <option value="">Selecione...</option>
              {(accountsQuery.data ?? []).map((a) => (
                <option key={a.id} value={a.id}>{a.name} ({formatCurrency(a.currentBalance)})</option>
              ))}
            </SelectField>

            <div className="grid gap-3 sm:grid-cols-2">
              <InputField label="Valor da baixa (R$)" type="number" step="0.01" required value={settleAmount} onChange={(e) => setSettleAmount(e.target.value)} />
              <InputField label="Data" type="date" required value={settleDate} onChange={(e) => setSettleDate(e.target.value)} />
            </div>

            <SelectField label="Forma" value={settleMethod} onChange={(e) => setSettleMethod(Number(e.target.value))}>
              {Object.entries(paymentMethodLabels).map(([k, v]) => (
                <option key={k} value={k}>{v}</option>
              ))}
            </SelectField>

            <InputField label="Observações (opcional)" value={settleNotes} onChange={(e) => setSettleNotes(e.target.value)} />

            <div className="flex justify-end gap-2">
              <Button type="button" variant="secondary" onClick={() => setSettleTarget(null)}>Cancelar</Button>
              <Button type="submit" variant="accent" disabled={settleMutation.isPending}>
                {settleMutation.isPending ? 'Registrando...' : 'Confirmar Baixa'}
              </Button>
            </div>
          </form>
        )}
      </Modal>

      <Modal open={Boolean(detailTarget)} title="Detalhes do Lançamento" onClose={() => { setDetailTarget(null); setReversingId(null) }} maxWidthClass="max-w-2xl">
        {detailTarget && (
          <div className="space-y-5">
            <div className="grid gap-3 rounded-md border border-slate-200 bg-slate-50 p-4 text-sm sm:grid-cols-3">
              <div>
                <span className="text-xs text-slate-500">Valor Total</span>
                <p className="font-bold text-nex-dark">{formatCurrency(detailTarget.amount)}</p>
              </div>
              <div>
                <span className="text-xs text-slate-500">Já Baixado</span>
                <p className="font-bold text-emerald-700">{formatCurrency(detailTarget.paidAmount)}</p>
              </div>
              <div>
                <span className="text-xs text-slate-500">Pendente</span>
                <p className="font-bold text-amber-700">{formatCurrency(detailTarget.remainingAmount)}</p>
              </div>
            </div>

            <div>
              <h4 className="mb-2 text-xs font-semibold uppercase tracking-wider text-slate-500">Histórico de Baixas</h4>
              {detailTarget.settlements.length === 0 ? (
                <p className="text-xs text-slate-500">Nenhuma baixa registrada até o momento.</p>
              ) : (
                <div className="space-y-2">
                  {detailTarget.settlements.map((s) => (
                    <div key={s.id} className="rounded-md border border-slate-200 p-3 text-xs">
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <div>
                          <span className="font-semibold text-nex-dark">{formatCurrency(s.amount)}</span>
                          <span className="text-slate-500"> em {formatDateBR(s.settlementDate)} • {s.financialAccountName} • {paymentMethodLabels[s.paymentMethod]}</span>
                        </div>
                        {s.isReversed ? (
                          <span className="rounded bg-red-50 px-2 py-0.5 font-medium text-red-700">
                            Estornada: {s.reversalReason}
                          </span>
                        ) : (
                          <Button variant="ghost" className="px-2 py-1 text-xs text-red-600" onClick={() => setReversingId(s.id)}>
                            <RotateCcw className="h-3.5 w-3.5" />
                            Estornar
                          </Button>
                        )}
                      </div>

                      {reversingId === s.id && (
                        <form
                          onSubmit={(e) => {
                            e.preventDefault()
                            reverseMutation.mutate({ titleId: detailTarget.id, settlementId: s.id })
                          }}
                          className="mt-3 flex gap-2 border-t border-slate-100 pt-2"
                        >
                          <input
                            type="text"
                            required
                            placeholder="Motivo obrigatório do estorno..."
                            value={reverseReason}
                            onChange={(e) => setReverseReason(e.target.value)}
                            className="flex-1 rounded border border-slate-300 px-2 py-1 text-xs"
                          />
                          <Button type="submit" variant="danger" className="px-3 py-1 text-xs" disabled={reverseMutation.isPending}>
                            Confirmar Estorno
                          </Button>
                        </form>
                      )}
                    </div>
                  ))}
                </div>
              )}
            </div>

            {detailTarget.paidAmount === 0 && detailTarget.status !== 5 && (
              <div className="flex justify-end border-t border-slate-100 pt-3">
                <Button
                  variant="danger"
                  onClick={() => {
                    if (window.confirm('Deseja realmente cancelar este lançamento?')) {
                      cancelMutation.mutate(detailTarget.id)
                    }
                  }}
                >
                  <Ban className="h-4 w-4" />
                  Cancelar Lançamento
                </Button>
              </div>
            )}
          </div>
        )}
      </Modal>
    </div>
  )
}
