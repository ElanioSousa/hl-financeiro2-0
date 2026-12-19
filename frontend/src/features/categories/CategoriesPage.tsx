import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Plus, Tags } from 'lucide-react'
import { apiRequest, type ApiError } from '../../services/apiClient'
import { useAuth } from '../../contexts/AuthContext'
import type { Category, CategoryType } from '../../types/api'
import { Card } from '../../components/ui/Card'
import { Button } from '../../components/ui/Button'
import { InputField, SelectField } from '../../components/ui/FormFields'
import { Modal } from '../../components/ui/Modal'
import { EmptyState, LoadingState } from '../../components/ui/States'
import { Badge } from '../../components/ui/Badge'
import { useToast } from '../../components/ui/Toast'

export function CategoriesPage() {
  const { activeTenant } = useAuth()
  const { showSuccess, showError } = useToast()
  const queryClient = useQueryClient()

  const [modalOpen, setModalOpen] = useState(false)
  const [name, setName] = useState('')
  const [type, setType] = useState<CategoryType>(2)
  const [filterType, setFilterType] = useState<string>('')

  const categoriesQuery = useQuery({
    queryKey: ['categories', activeTenant?.id, filterType],
    queryFn: () => {
      const qs = filterType ? `?type=${filterType}` : ''
      return apiRequest<Category[]>(`/categories${qs}`)
    },
    enabled: Boolean(activeTenant),
  })

  const createMutation = useMutation({
    mutationFn: () =>
      apiRequest<Category>('/categories', {
        method: 'POST',
        body: JSON.stringify({ name, type }),
      }),
    onSuccess: () => {
      showSuccess('Categoria criada!')
      setName('')
      setModalOpen(false)
      queryClient.invalidateQueries({ queryKey: ['categories'] })
    },
    onError: (err: ApiError) => showError(err.detail ?? err.title),
  })

  const toggleMutation = useMutation({
    mutationFn: ({ id, isActive }: { id: string; isActive: boolean }) =>
      apiRequest<Category>(`/categories/${id}/status?isActive=${isActive}`, { method: 'PATCH' }),
    onSuccess: () => {
      showSuccess('Status da categoria atualizado.')
      queryClient.invalidateQueries({ queryKey: ['categories'] })
    },
    onError: (err: ApiError) => showError(err.detail ?? err.title),
  })

  const categories = categoriesQuery.data ?? []

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-xl font-bold text-nex-dark">Categorias</h1>
          <p className="mt-1 text-sm text-slate-500">Organize suas receitas e despesas por natureza.</p>
        </div>
        <div className="flex items-center gap-3">
          <select
            value={filterType}
            onChange={(e) => setFilterType(e.target.value)}
            className="rounded-md border border-slate-300 bg-white px-3 py-2 text-sm text-nex-dark"
          >
            <option value="">Todos os tipos</option>
            <option value="1">Receitas</option>
            <option value="2">Despesas</option>
          </select>
          <Button variant="accent" onClick={() => setModalOpen(true)}>
            <Plus className="h-4 w-4" />
            Nova Categoria
          </Button>
        </div>
      </div>

      {categoriesQuery.isLoading ? (
        <LoadingState message="Carregando categorias..." />
      ) : categories.length === 0 ? (
        <EmptyState
          icon={<Tags className="h-5 w-5" />}
          title="Nenhuma categoria encontrada"
          description="Crie categorias para classificar suas contas a pagar e a receber."
          action={<Button variant="accent" onClick={() => setModalOpen(true)}>Nova Categoria</Button>}
        />
      ) : (
        <Card>
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="border-b border-slate-200 bg-slate-50 text-xs uppercase text-slate-500">
                <tr>
                  <th className="px-4 py-3">Nome</th>
                  <th className="px-4 py-3">Tipo</th>
                  <th className="px-4 py-3">Status</th>
                  <th className="px-4 py-3 text-right">Ações</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {categories.map((c) => (
                  <tr key={c.id} className="hover:bg-slate-50">
                    <td className="px-4 py-3 font-medium text-nex-dark">{c.name}</td>
                    <td className="px-4 py-3">
                      <Badge tone={c.type === 1 ? 'green' : 'red'}>
                        {c.type === 1 ? 'Receita' : 'Despesa'}
                      </Badge>
                    </td>
                    <td className="px-4 py-3">
                      <Badge tone={c.isActive ? 'blue' : 'neutral'}>{c.isActive ? 'Ativa' : 'Inativa'}</Badge>
                    </td>
                    <td className="px-4 py-3 text-right">
                      <Button
                        variant="ghost"
                        className="px-2 py-1 text-xs"
                        onClick={() => toggleMutation.mutate({ id: c.id, isActive: !c.isActive })}
                      >
                        {c.isActive ? 'Inativar' : 'Ativar'}
                      </Button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </Card>
      )}

      <Modal open={modalOpen} title="Nova Categoria" onClose={() => setModalOpen(false)}>
        <form
          onSubmit={(e) => {
            e.preventDefault()
            if (name.trim()) createMutation.mutate()
          }}
          className="space-y-4"
        >
          <InputField label="Nome da categoria" required value={name} onChange={(e) => setName(e.target.value)} placeholder="Ex.: Vendas, Aluguel, Energia" />
          <SelectField label="Tipo" value={type} onChange={(e) => setType(Number(e.target.value) as CategoryType)}>
            <option value={1}>Receita</option>
            <option value={2}>Despesa</option>
          </SelectField>
          <div className="flex justify-end gap-2">
            <Button type="button" variant="secondary" onClick={() => setModalOpen(false)}>Cancelar</Button>
            <Button type="submit" variant="accent" disabled={createMutation.isPending}>Salvar</Button>
          </div>
        </form>
      </Modal>
    </div>
  )
}
