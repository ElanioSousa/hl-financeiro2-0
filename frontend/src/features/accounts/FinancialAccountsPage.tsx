import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { zodResolver } from '@hookform/resolvers/zod'
import { ArrowLeftRight, Landmark, Plus, SlidersHorizontal, FileText } from 'lucide-react'
import { apiRequest, type ApiError } from '../../services/apiClient'
import { useAuth } from '../../contexts/AuthContext'
import type { AccountType, FinancialAccount, TransactionItem } from '../../types/api'
import { accountTypeLabels, formatCurrency, formatDateBR, todayIsoDate } from '../../utils/format'
import { Card, CardContent, CardHeader } from '../../components/ui/Card'
import { Button } from '../../components/ui/Button'
import { InputField, SelectField } from '../../components/ui/FormFields'
import { Modal } from '../../components/ui/Modal'
import { EmptyState, LoadingState } from '../../components/ui/States'
import { Badge } from '../../components/ui/Badge'
import { useToast } from '../../components/ui/Toast'

const createAccountSchema = z.object({
  name: z.string().min(2, 'Nome da conta obrigatório.'),
  accountType: z.coerce.number().min(1).max(4),
  bankName: z.string().optional(),
  agency: z.string().optional(),
  accountIdentifier: z.string().optional(),
  initialBalance: z.coerce.number().min(0, 'Saldo inicial não pode ser negativo.'),
  initialBalanceDate: z.string().min(10),
})

type CreateAccountForm = z.infer<typeof createAccountSchema>

const transferSchema = z.object({
  sourceAccountId: z.string().min(1, 'Selecione a conta de origem.'),
  destinationAccountId: z.string().min(1, 'Selecione a conta de destino.'),
  amount: z.coerce.number().positive('Valor deve ser maior que zero.'),
  transferDate: z.string().min(10),
  description: z.string().min(2, 'Descrição obrigatória.'),
})

type TransferForm = z.infer<typeof transferSchema>

export function FinancialAccountsPage() {
  const { activeTenant } = useAuth()
  const { showSuccess, showError } = useToast()
  const queryClient = useQueryClient()

  const [createOpen, setCreateOpen] = useState(false)
  const [transferOpen, setTransferOpen] = useState(false)
  const [adjustAccount, setAdjustAccount] = useState<FinancialAccount | null>(null)
  const [newBalance, setNewBalance] = useState('')
  const [adjustReason, setAdjustReason] = useState('')
  const [statementAccount, setStatementAccount] = useState<FinancialAccount | null>(null)

  const accountsQuery = useQuery({
    queryKey: ['financial-accounts', activeTenant?.id],
    queryFn: () => apiRequest<FinancialAccount[]>('/financial-accounts'),
    enabled: Boolean(activeTenant),
  })

  const statementQuery = useQuery({
    queryKey: ['account-statement', activeTenant?.id, statementAccount?.id],
    queryFn: () => apiRequest<TransactionItem[]>(`/financial-accounts/${statementAccount!.id}/statement`),
    enabled: Boolean(activeTenant && statementAccount),
  })

  const createForm = useForm<CreateAccountForm>({
    resolver: zodResolver(createAccountSchema),
    defaultValues: { accountType: 1, initialBalance: 0, initialBalanceDate: todayIsoDate() },
  })

  const transferForm = useForm<TransferForm>({
    resolver: zodResolver(transferSchema),
    defaultValues: { transferDate: todayIsoDate() },
  })

  const createMutation = useMutation({
    mutationFn: (data: CreateAccountForm) =>
      apiRequest<FinancialAccount>('/financial-accounts', { method: 'POST', body: JSON.stringify(data) }),
    onSuccess: () => {
      showSuccess('Conta financeira cadastrada!')
      setCreateOpen(false)
      createForm.reset({ accountType: 1, initialBalance: 0, initialBalanceDate: todayIsoDate() })
      queryClient.invalidateQueries({ queryKey: ['financial-accounts'] })
      queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] })
    },
    onError: (err: ApiError) => showError(err.detail ?? err.title),
  })

  const transferMutation = useMutation({
    mutationFn: (data: TransferForm) =>
      apiRequest('/financial-accounts/transfers', {
        method: 'POST',
        headers: { 'Idempotency-Key': crypto.randomUUID() },
        body: JSON.stringify(data),
      }),
    onSuccess: () => {
      showSuccess('Transferência realizada com sucesso!')
      setTransferOpen(false)
      transferForm.reset({ transferDate: todayIsoDate() })
      queryClient.invalidateQueries({ queryKey: ['financial-accounts'] })
      queryClient.invalidateQueries({ queryKey: ['transactions'] })
    },
    onError: (err: ApiError) => showError(err.detail ?? err.title),
  })

  const adjustMutation = useMutation({
    mutationFn: () =>
      apiRequest(`/financial-accounts/${adjustAccount!.id}/adjustments`, {
        method: 'POST',
        headers: { 'Idempotency-Key': crypto.randomUUID() },
        body: JSON.stringify({
          newBalance: Number(newBalance),
          adjustmentDate: todayIsoDate(),
          reason: adjustReason,
        }),
      }),
    onSuccess: () => {
      showSuccess('Saldo ajustado e registrado no extrato.')
      setAdjustAccount(null)
      setNewBalance('')
      setAdjustReason('')
      queryClient.invalidateQueries({ queryKey: ['financial-accounts'] })
      queryClient.invalidateQueries({ queryKey: ['dashboard-summary'] })
    },
    onError: (err: ApiError) => showError(err.detail ?? err.title),
  })

  const accounts = accountsQuery.data ?? []
  const totalBalance = accounts.filter((a) => a.isActive).reduce((acc, a) => acc + a.currentBalance, 0)

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-xl font-bold text-nex-dark">Contas Financeiras</h1>
          <p className="mt-1 text-sm text-slate-500">
            Saldo disponível consolidado:{' '}
            <strong className="text-nex-dark">{formatCurrency(totalBalance)}</strong>
          </p>
        </div>
        <div className="flex flex-wrap gap-2">
          <Button variant="secondary" onClick={() => setTransferOpen(true)} disabled={accounts.length < 2}>
            <ArrowLeftRight className="h-4 w-4" />
            Transferir
          </Button>
          <Button variant="accent" onClick={() => setCreateOpen(true)}>
            <Plus className="h-4 w-4" />
            Nova Conta
          </Button>
        </div>
      </div>

      {accountsQuery.isLoading ? (
        <LoadingState message="Carregando contas financeiras..." />
      ) : accounts.length === 0 ? (
        <EmptyState
          icon={<Landmark className="h-5 w-5" />}
          title="Nenhuma conta cadastrada"
          description="Cadastre sua conta bancária ou dinheiro em caixa para registrar pagamentos e recebimentos."
          action={
            <Button variant="accent" onClick={() => setCreateOpen(true)}>
              Cadastrar primeira conta
            </Button>
          }
        />
      ) : (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          {accounts.map((acc) => (
            <Card key={acc.id}>
              <CardHeader
                title={acc.name}
                subtitle={accountTypeLabels[acc.accountType as AccountType]}
                action={<Badge tone={acc.isActive ? 'green' : 'neutral'}>{acc.isActive ? 'Ativa' : 'Inativa'}</Badge>}
              />
              <CardContent className="space-y-4">
                <div>
                  <span className="text-xs text-slate-500">Saldo Atual</span>
                  <p className={`text-2xl font-bold ${acc.currentBalance >= 0 ? 'text-nex-dark' : 'text-red-600'}`}>
                    {formatCurrency(acc.currentBalance)}
                  </p>
                  {acc.bankName && (
                    <p className="mt-1 text-xs text-slate-500">
                      {acc.bankName} {acc.agency ? `• Ag ${acc.agency}` : ''} {acc.accountIdentifier ? `• ${acc.accountIdentifier}` : ''}
                    </p>
                  )}
                </div>

                <div className="flex gap-2 border-t border-slate-100 pt-3">
                  <Button variant="secondary" className="flex-1 px-2 py-1.5 text-xs" onClick={() => setStatementAccount(acc)}>
                    <FileText className="h-3.5 w-3.5" />
                    Extrato
                  </Button>
                  <Button
                    variant="ghost"
                    className="flex-1 px-2 py-1.5 text-xs"
                    onClick={() => {
                      setAdjustAccount(acc)
                      setNewBalance(String(acc.currentBalance))
                    }}
                  >
                    <SlidersHorizontal className="h-3.5 w-3.5" />
                    Ajustar
                  </Button>
                </div>
              </CardContent>
            </Card>
          ))}
        </div>
      )}

      <Modal open={createOpen} title="Nova Conta Financeira" onClose={() => setCreateOpen(false)}>
        <form onSubmit={createForm.handleSubmit((d) => createMutation.mutate(d))} className="space-y-4">
          <InputField label="Nome da conta" placeholder="Ex.: Caixa Loja ou Nubank" error={createForm.formState.errors.name?.message} {...createForm.register('name')} />
          <SelectField label="Tipo" {...createForm.register('accountType')}>
            <option value={1}>Conta Corrente</option>
            <option value={2}>Dinheiro em Caixa</option>
            <option value={3}>Poupança</option>
            <option value={4}>Outra</option>
          </SelectField>
          <div className="grid gap-3 sm:grid-cols-3">
            <InputField label="Banco" {...createForm.register('bankName')} />
            <InputField label="Agência" {...createForm.register('agency')} />
            <InputField label="Identificador" {...createForm.register('accountIdentifier')} />
          </div>
          <div className="grid gap-3 sm:grid-cols-2">
            <InputField label="Saldo inicial (R$)" type="number" step="0.01" error={createForm.formState.errors.initialBalance?.message} {...createForm.register('initialBalance')} />
            <InputField label="Data do saldo inicial" type="date" {...createForm.register('initialBalanceDate')} />
          </div>
          <div className="flex justify-end gap-2">
            <Button type="button" variant="secondary" onClick={() => setCreateOpen(false)}>Cancelar</Button>
            <Button type="submit" variant="accent" disabled={createMutation.isPending}>Salvar</Button>
          </div>
        </form>
      </Modal>

      <Modal open={transferOpen} title="Transferência entre Contas" onClose={() => setTransferOpen(false)}>
        <form onSubmit={transferForm.handleSubmit((d) => transferMutation.mutate(d))} className="space-y-4">
          <SelectField label="Conta de Origem" error={transferForm.formState.errors.sourceAccountId?.message} {...transferForm.register('sourceAccountId')}>
            <option value="">Selecione...</option>
            {accounts.filter((a) => a.isActive).map((a) => (
              <option key={a.id} value={a.id}>{a.name} ({formatCurrency(a.currentBalance)})</option>
            ))}
          </SelectField>
          <SelectField label="Conta de Destino" error={transferForm.formState.errors.destinationAccountId?.message} {...transferForm.register('destinationAccountId')}>
            <option value="">Selecione...</option>
            {accounts.filter((a) => a.isActive).map((a) => (
              <option key={a.id} value={a.id}>{a.name} ({formatCurrency(a.currentBalance)})</option>
            ))}
          </SelectField>
          <div className="grid gap-3 sm:grid-cols-2">
            <InputField label="Valor (R$)" type="number" step="0.01" error={transferForm.formState.errors.amount?.message} {...transferForm.register('amount')} />
            <InputField label="Data" type="date" {...transferForm.register('transferDate')} />
          </div>
          <InputField label="Descrição" placeholder="Ex.: Depósito do caixa no banco" error={transferForm.formState.errors.description?.message} {...transferForm.register('description')} />
          <div className="flex justify-end gap-2">
            <Button type="button" variant="secondary" onClick={() => setTransferOpen(false)}>Cancelar</Button>
            <Button type="submit" variant="accent" disabled={transferMutation.isPending}>Confirmar Transferência</Button>
          </div>
        </form>
      </Modal>

      <Modal open={Boolean(adjustAccount)} title={`Ajustar Saldo — ${adjustAccount?.name ?? ''}`} onClose={() => setAdjustAccount(null)}>
        <form
          onSubmit={(e) => {
            e.preventDefault()
            adjustMutation.mutate()
          }}
          className="space-y-4"
        >
          <InputField label="Novo Saldo Real (R$)" type="number" step="0.01" required value={newBalance} onChange={(e) => setNewBalance(e.target.value)} />
          <InputField label="Motivo do Ajuste" required value={adjustReason} onChange={(e) => setAdjustReason(e.target.value)} placeholder="Ex.: Conferência de caixa físico" />
          <div className="flex justify-end gap-2">
            <Button type="button" variant="secondary" onClick={() => setAdjustAccount(null)}>Cancelar</Button>
            <Button type="submit" variant="accent" disabled={adjustMutation.isPending}>Aplicar Ajuste</Button>
          </div>
        </form>
      </Modal>

      <Modal open={Boolean(statementAccount)} title={`Extrato — ${statementAccount?.name ?? ''}`} onClose={() => setStatementAccount(null)} maxWidthClass="max-w-2xl">
        {statementQuery.isLoading ? (
          <LoadingState message="Carregando extrato..." />
        ) : (statementQuery.data ?? []).length === 0 ? (
          <p className="text-sm text-slate-500">Nenhuma movimentação registrada nesta conta.</p>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="border-b border-slate-200 text-xs uppercase text-slate-500">
                <tr>
                  <th className="py-2 pr-3">Data</th>
                  <th className="py-2 pr-3">Histórico</th>
                  <th className="py-2 text-right">Valor</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {(statementQuery.data ?? []).map((tx) => (
                  <tr key={tx.id}>
                    <td className="py-2 pr-3 text-xs text-slate-500">{formatDateBR(tx.transactionDate)}</td>
                    <td className="py-2 pr-3 text-nex-dark">{tx.description}</td>
                    <td className={`py-2 text-right font-semibold ${tx.transactionType === 1 ? 'text-emerald-700' : 'text-red-600'}`}>
                      {tx.transactionType === 1 ? '+' : '-'} {formatCurrency(tx.amount)}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </Modal>
    </div>
  )
}
