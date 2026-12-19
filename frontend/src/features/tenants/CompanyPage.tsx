import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { zodResolver } from '@hookform/resolvers/zod'
import { Building2, Plus, UserPlus } from 'lucide-react'
import { apiRequest, type ApiError } from '../../services/apiClient'
import { useAuth } from '../../contexts/AuthContext'
import type { TenantDetail, TenantMember, TenantRole } from '../../types/api'
import { roleLabels } from '../../utils/format'
import { Card, CardContent, CardHeader } from '../../components/ui/Card'
import { Button } from '../../components/ui/Button'
import { InputField, SelectField } from '../../components/ui/FormFields'
import { Modal } from '../../components/ui/Modal'
import { LoadingState } from '../../components/ui/States'
import { Badge } from '../../components/ui/Badge'
import { useToast } from '../../components/ui/Toast'

const companySchema = z.object({
  legalName: z.string().min(2, 'Razão social obrigatória.'),
  tradeName: z.string().min(2, 'Nome fantasia obrigatório.'),
  document: z.string().min(11, 'CNPJ/CPF obrigatório.'),
  phone: z.string().optional(),
  email: z.string().email('E-mail inválido.').optional().or(z.literal('')),
  address: z.string().optional(),
  city: z.string().optional(),
  state: z.string().max(2).optional(),
})

type CompanyForm = z.infer<typeof companySchema>

export function CompanyPage() {
  const { activeTenant, refreshProfile, selectTenant } = useAuth()
  const { showSuccess, showError } = useToast()
  const queryClient = useQueryClient()
  const [newCompanyModal, setNewCompanyModal] = useState(false)
  const [memberEmail, setMemberEmail] = useState('')
  const [memberRole, setMemberRole] = useState<TenantRole>(3)

  const currentQuery = useQuery({
    queryKey: ['tenant-current', activeTenant?.id],
    queryFn: () => apiRequest<TenantDetail>('/tenants/current'),
    enabled: Boolean(activeTenant),
  })

  const canManage = activeTenant && (activeTenant.role === 1 || activeTenant.role === 2)

  const membersQuery = useQuery({
    queryKey: ['tenant-members', activeTenant?.id],
    queryFn: () => apiRequest<TenantMember[]>('/tenants/current/members'),
    enabled: Boolean(canManage),
  })

  const editForm = useForm<CompanyForm>({
    resolver: zodResolver(companySchema),
    values: currentQuery.data
      ? {
          legalName: currentQuery.data.legalName,
          tradeName: currentQuery.data.tradeName,
          document: currentQuery.data.document,
          phone: currentQuery.data.phone ?? '',
          email: currentQuery.data.email ?? '',
          address: currentQuery.data.address ?? '',
          city: currentQuery.data.city ?? '',
          state: currentQuery.data.state ?? '',
        }
      : undefined,
  })

  const createForm = useForm<CompanyForm>({ resolver: zodResolver(companySchema) })

  const updateMutation = useMutation({
    mutationFn: (data: CompanyForm) =>
      apiRequest<TenantDetail>('/tenants/current', {
        method: 'PUT',
        body: JSON.stringify({
          ...data,
          currency: 'BRL',
          timezone: 'America/Fortaleza',
        }),
      }),
    onSuccess: async () => {
      showSuccess('Dados da empresa atualizados com sucesso.')
      await refreshProfile()
      queryClient.invalidateQueries({ queryKey: ['tenant-current'] })
    },
    onError: (err: ApiError) => showError(err.detail ?? err.title),
  })

  const createMutation = useMutation({
    mutationFn: (data: CompanyForm) =>
      apiRequest<TenantDetail>('/tenants', {
        method: 'POST',
        body: JSON.stringify(data),
      }),
    onSuccess: async (created) => {
      showSuccess('Nova empresa cadastrada!')
      setNewCompanyModal(false)
      createForm.reset()
      await refreshProfile()
      selectTenant(created.id)
    },
    onError: (err: ApiError) => showError(err.detail ?? err.title),
  })

  const addMemberMutation = useMutation({
    mutationFn: () =>
      apiRequest<TenantMember>('/tenants/current/members', {
        method: 'POST',
        body: JSON.stringify({ email: memberEmail, role: memberRole }),
      }),
    onSuccess: () => {
      showSuccess('Usuário associado à empresa.')
      setMemberEmail('')
      queryClient.invalidateQueries({ queryKey: ['tenant-members'] })
    },
    onError: (err: ApiError) => showError(err.detail ?? err.title),
  })

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-xl font-bold text-nex-dark">Empresa e Usuários</h1>
          <p className="mt-1 text-sm text-slate-500">
            Gerencie os dados cadastrais da empresa ativa e os acessos da equipe.
          </p>
        </div>
        <Button variant="accent" onClick={() => setNewCompanyModal(true)}>
          <Plus className="h-4 w-4" />
          Nova Empresa
        </Button>
      </div>

      {currentQuery.isLoading ? (
        <LoadingState message="Carregando dados da empresa..." />
      ) : currentQuery.data ? (
        <Card>
          <CardHeader
            title={currentQuery.data.tradeName}
            subtitle={`CNPJ/CPF: ${currentQuery.data.document} • Seu perfil: ${roleLabels[currentQuery.data.currentUserRole]}`}
          />
          <CardContent>
            <form
              onSubmit={editForm.handleSubmit((data) => updateMutation.mutate(data))}
              className="grid gap-4 sm:grid-cols-2"
            >
              <InputField label="Razão Social" error={editForm.formState.errors.legalName?.message} {...editForm.register('legalName')} disabled={!canManage} />
              <InputField label="Nome Fantasia" error={editForm.formState.errors.tradeName?.message} {...editForm.register('tradeName')} disabled={!canManage} />
              <InputField label="CNPJ / CPF" error={editForm.formState.errors.document?.message} {...editForm.register('document')} disabled={!canManage} />
              <InputField label="Telefone" {...editForm.register('phone')} disabled={!canManage} />
              <InputField label="E-mail" type="email" error={editForm.formState.errors.email?.message} {...editForm.register('email')} disabled={!canManage} />
              <InputField label="Endereço" {...editForm.register('address')} disabled={!canManage} />
              <InputField label="Cidade" {...editForm.register('city')} disabled={!canManage} />
              <InputField label="UF" maxLength={2} {...editForm.register('state')} disabled={!canManage} />

              {canManage && (
                <div className="sm:col-span-2 flex justify-end">
                  <Button type="submit" variant="accent" disabled={updateMutation.isPending}>
                    {updateMutation.isPending ? 'Salvando...' : 'Salvar Alterações'}
                  </Button>
                </div>
              )}
            </form>
          </CardContent>
        </Card>
      ) : null}

      {canManage && (
        <Card>
          <CardHeader title="Usuários com Acesso" subtitle="Associe usuários já cadastrados no HL Finance" />
          <CardContent className="space-y-4">
            <form
              onSubmit={(e) => {
                e.preventDefault()
                if (memberEmail) addMemberMutation.mutate()
              }}
              className="flex flex-wrap items-end gap-3"
            >
              <div className="min-w-[240px] flex-1">
                <InputField
                  label="E-mail do usuário"
                  type="email"
                  value={memberEmail}
                  onChange={(e) => setMemberEmail(e.target.value)}
                  placeholder="colaborador@empresa.com.br"
                />
              </div>
              <div className="w-48">
                <SelectField
                  label="Papel"
                  value={memberRole}
                  onChange={(e) => setMemberRole(Number(e.target.value) as TenantRole)}
                >
                  <option value={2}>Administrador</option>
                  <option value={3}>Operador</option>
                  <option value={4}>Visualizador</option>
                </SelectField>
              </div>
              <Button type="submit" variant="primary" disabled={addMemberMutation.isPending}>
                <UserPlus className="h-4 w-4" />
                Associar
              </Button>
            </form>

            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="border-b border-slate-200 text-xs uppercase text-slate-500">
                  <tr>
                    <th className="py-2.5 pr-4">Nome</th>
                    <th className="py-2.5 pr-4">E-mail</th>
                    <th className="py-2.5 pr-4">Papel</th>
                    <th className="py-2.5">Status</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {(membersQuery.data ?? []).map((m) => (
                    <tr key={m.userId}>
                      <td className="py-2.5 pr-4 font-medium text-nex-dark">{m.fullName}</td>
                      <td className="py-2.5 pr-4 text-slate-600">{m.email}</td>
                      <td className="py-2.5 pr-4">
                        <Badge tone="blue">{roleLabels[m.role]}</Badge>
                      </td>
                      <td className="py-2.5">
                        <Badge tone={m.isActive ? 'green' : 'neutral'}>
                          {m.isActive ? 'Ativo' : 'Inativo'}
                        </Badge>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </CardContent>
        </Card>
      )}

      <Modal open={newCompanyModal} title="Cadastrar Nova Empresa" onClose={() => setNewCompanyModal(false)}>
        <form onSubmit={createForm.handleSubmit((data) => createMutation.mutate(data))} className="space-y-4">
          <InputField label="Razão Social" error={createForm.formState.errors.legalName?.message} {...createForm.register('legalName')} />
          <InputField label="Nome Fantasia" error={createForm.formState.errors.tradeName?.message} {...createForm.register('tradeName')} />
          <InputField label="CNPJ / CPF" error={createForm.formState.errors.document?.message} {...createForm.register('document')} />
          <InputField label="Cidade" {...createForm.register('city')} />
          <div className="flex justify-end gap-2 pt-2">
            <Button type="button" variant="secondary" onClick={() => setNewCompanyModal(false)}>
              Cancelar
            </Button>
            <Button type="submit" variant="accent" disabled={createMutation.isPending}>
              <Building2 className="h-4 w-4" />
              {createMutation.isPending ? 'Cadastrando...' : 'Cadastrar Empresa'}
            </Button>
          </div>
        </form>
      </Modal>
    </div>
  )
}
