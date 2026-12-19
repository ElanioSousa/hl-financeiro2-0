import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { zodResolver } from '@hookform/resolvers/zod'
import { Plus, Users } from 'lucide-react'
import { apiRequest, type ApiError } from '../../services/apiClient'
import { useAuth } from '../../contexts/AuthContext'
import type { Contact } from '../../types/api'
import { contactTypeLabels } from '../../utils/format'
import { Card, CardContent } from '../../components/ui/Card'
import { Button } from '../../components/ui/Button'
import { InputField, SelectField, TextareaField } from '../../components/ui/FormFields'
import { Modal } from '../../components/ui/Modal'
import { EmptyState, LoadingState } from '../../components/ui/States'
import { Badge } from '../../components/ui/Badge'
import { useToast } from '../../components/ui/Toast'

const contactSchema = z.object({
  name: z.string().min(2, 'Nome é obrigatório.'),
  document: z.string().optional(),
  contactType: z.coerce.number().min(1).max(3),
  phone: z.string().optional(),
  email: z.string().email('E-mail inválido.').optional().or(z.literal('')),
  address: z.string().optional(),
  notes: z.string().optional(),
})

type ContactForm = z.infer<typeof contactSchema>

export function ContactsPage() {
  const { activeTenant } = useAuth()
  const { showSuccess, showError } = useToast()
  const queryClient = useQueryClient()

  const [modalOpen, setModalOpen] = useState(false)
  const [search, setSearch] = useState('')
  const [typeFilter, setTypeFilter] = useState('')

  const contactsQuery = useQuery({
    queryKey: ['contacts', activeTenant?.id, search, typeFilter],
    queryFn: () => {
      const params = new URLSearchParams()
      if (search) params.set('search', search)
      if (typeFilter) params.set('contactType', typeFilter)
      return apiRequest<Contact[]>(`/contacts?${params.toString()}`)
    },
    enabled: Boolean(activeTenant),
  })

  const form = useForm<ContactForm>({
    resolver: zodResolver(contactSchema),
    defaultValues: { contactType: 1 },
  })

  const createMutation = useMutation({
    mutationFn: (data: ContactForm) =>
      apiRequest<Contact>('/contacts', { method: 'POST', body: JSON.stringify(data) }),
    onSuccess: () => {
      showSuccess('Contato cadastrado com sucesso!')
      setModalOpen(false)
      form.reset({ contactType: 1 })
      queryClient.invalidateQueries({ queryKey: ['contacts'] })
    },
    onError: (err: ApiError) => showError(err.detail ?? err.title),
  })

  const contacts = contactsQuery.data ?? []

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-xl font-bold text-nex-dark">Clientes e Fornecedores</h1>
          <p className="mt-1 text-sm text-slate-500">Cadastre seus clientes e fornecedores para vincular aos lançamentos.</p>
        </div>
        <Button variant="accent" onClick={() => setModalOpen(true)}>
          <Plus className="h-4 w-4" />
          Novo Cadastro
        </Button>
      </div>

      <Card>
        <CardContent className="grid gap-4 sm:grid-cols-2">
          <InputField label="Buscar por nome ou CPF/CNPJ" value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Digite para filtrar..." />
          <SelectField label="Tipo" value={typeFilter} onChange={(e) => setTypeFilter(e.target.value)}>
            <option value="">Todos</option>
            <option value="1">Clientes</option>
            <option value="2">Fornecedores</option>
          </SelectField>
        </CardContent>
      </Card>

      {contactsQuery.isLoading ? (
        <LoadingState message="Carregando contatos..." />
      ) : contacts.length === 0 ? (
        <EmptyState
          icon={<Users className="h-5 w-5" />}
          title="Nenhum cliente ou fornecedor"
          description="Cadastre clientes e fornecedores para acompanhar melhor quem paga e quem recebe."
          action={<Button variant="accent" onClick={() => setModalOpen(true)}>Cadastrar agora</Button>}
        />
      ) : (
        <Card>
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="border-b border-slate-200 bg-slate-50 text-xs uppercase text-slate-500">
                <tr>
                  <th className="px-4 py-3">Nome</th>
                  <th className="px-4 py-3">Tipo</th>
                  <th className="px-4 py-3">CPF / CNPJ</th>
                  <th className="px-4 py-3">Telefone</th>
                  <th className="px-4 py-3">E-mail</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {contacts.map((c) => (
                  <tr key={c.id} className="hover:bg-slate-50">
                    <td className="px-4 py-3 font-medium text-nex-dark">{c.name}</td>
                    <td className="px-4 py-3">
                      <Badge tone={c.contactType === 1 ? 'green' : c.contactType === 2 ? 'amber' : 'blue'}>
                        {contactTypeLabels[c.contactType]}
                      </Badge>
                    </td>
                    <td className="px-4 py-3 text-slate-600">{c.document ?? '-'}</td>
                    <td className="px-4 py-3 text-slate-600">{c.phone ?? '-'}</td>
                    <td className="px-4 py-3 text-slate-600">{c.email ?? '-'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Card>
      )}

      <Modal open={modalOpen} title="Novo Cliente / Fornecedor" onClose={() => setModalOpen(false)}>
        <form onSubmit={form.handleSubmit((d) => createMutation.mutate(d))} className="space-y-4">
          <InputField label="Nome / Razão Social" error={form.formState.errors.name?.message} {...form.register('name')} />
          <div className="grid gap-3 sm:grid-cols-2">
            <SelectField label="Tipo" {...form.register('contactType')}>
              <option value={1}>Cliente</option>
              <option value={2}>Fornecedor</option>
              <option value={3}>Ambos</option>
            </SelectField>
            <InputField label="CPF / CNPJ" {...form.register('document')} />
          </div>
          <div className="grid gap-3 sm:grid-cols-2">
            <InputField label="Telefone" {...form.register('phone')} />
            <InputField label="E-mail" type="email" error={form.formState.errors.email?.message} {...form.register('email')} />
          </div>
          <InputField label="Endereço" {...form.register('address')} />
          <TextareaField label="Observações" {...form.register('notes')} />
          <div className="flex justify-end gap-2">
            <Button type="button" variant="secondary" onClick={() => setModalOpen(false)}>Cancelar</Button>
            <Button type="submit" variant="accent" disabled={createMutation.isPending}>Salvar</Button>
          </div>
        </form>
      </Modal>
    </div>
  )
}
