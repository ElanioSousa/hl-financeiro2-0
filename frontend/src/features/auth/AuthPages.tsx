import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { apiRequest, type ApiError } from '../../services/apiClient'
import { useAuth } from '../../contexts/AuthContext'
import type { AuthResponse } from '../../types/api'
import { InputField } from '../../components/ui/FormFields'
import { Button } from '../../components/ui/Button'
import { Card, CardContent } from '../../components/ui/Card'

const loginSchema = z.object({
  email: z.string().email('Informe um e-mail válido.'),
  password: z.string().min(1, 'Informe sua senha.'),
})

type LoginForm = z.infer<typeof loginSchema>

export function LoginPage() {
  const navigate = useNavigate()
  const { loginWithResponse } = useAuth()
  const [serverError, setServerError] = useState<string | null>(null)

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<LoginForm>({ resolver: zodResolver(loginSchema) })

  const onSubmit = async (data: LoginForm) => {
    setServerError(null)
    try {
      const res = await apiRequest<AuthResponse>('/auth/login', {
        method: 'POST',
        body: JSON.stringify(data),
      }, true)
      loginWithResponse(res)
      navigate('/', { replace: true })
    } catch (err) {
      const apiErr = err as ApiError
      setServerError(apiErr.detail ?? apiErr.title ?? 'Falha ao entrar.')
    }
  }

  return (
    <div className="flex min-h-screen items-center justify-center bg-slate-100 px-4 py-10">
      <div className="w-full max-w-md space-y-6">
        <div className="flex flex-col items-center text-center">
          <img
            src="/assets/logo-vertical.png"
            alt="HL Soft"
            className="h-24 w-auto object-contain"
          />
          <h1 className="mt-3 text-xl font-bold text-nex-dark">HL Finance</h1>
          <p className="text-xs text-slate-500">Acesse sua gestão financeira empresarial</p>
        </div>

        <Card>
          <CardContent>
            <form onSubmit={handleSubmit(onSubmit)} className="space-y-4">
              {serverError && (
                <div className="rounded-md border border-red-200 bg-red-50 px-3 py-2 text-xs text-red-800">
                  {serverError}
                </div>
              )}

              <InputField
                label="E-mail"
                type="email"
                placeholder="voce@empresa.com.br"
                error={errors.email?.message}
                {...register('email')}
              />

              <InputField
                label="Senha"
                type="password"
                placeholder="••••••••"
                error={errors.password?.message}
                {...register('password')}
              />

              <div className="flex items-center justify-between text-xs">
                <Link to="/recuperar-senha" className="font-medium text-hl-blue hover:underline">
                  Esqueci minha senha
                </Link>
              </div>

              <Button type="submit" variant="accent" className="w-full" disabled={isSubmitting}>
                {isSubmitting ? 'Entrando...' : 'Entrar'}
              </Button>
            </form>

            <div className="mt-5 border-t border-slate-100 pt-4 text-center text-xs text-slate-600">
              Ainda não tem conta?{' '}
              <Link to="/cadastro" className="font-semibold text-hl-blue hover:underline">
                Criar conta e empresa
              </Link>
            </div>
          </CardContent>
        </Card>
      </div>
    </div>
  )
}

const registerSchema = z.object({
  fullName: z.string().min(2, 'Informe seu nome completo.'),
  email: z.string().email('E-mail inválido.'),
  password: z.string().min(8, 'A senha deve ter no mínimo 8 caracteres.'),
  companyLegalName: z.string().min(2, 'Informe o nome empresarial / razão social.'),
  companyTradeName: z.string().optional(),
  companyDocument: z.string().min(11, 'Informe o CNPJ ou CPF.'),
})

type RegisterForm = z.infer<typeof registerSchema>

export function RegisterPage() {
  const navigate = useNavigate()
  const { loginWithResponse } = useAuth()
  const [serverError, setServerError] = useState<string | null>(null)

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<RegisterForm>({ resolver: zodResolver(registerSchema) })

  const onSubmit = async (data: RegisterForm) => {
    setServerError(null)
    try {
      const res = await apiRequest<AuthResponse>('/auth/register', {
        method: 'POST',
        body: JSON.stringify(data),
      }, true)
      loginWithResponse(res)
      navigate('/', { replace: true })
    } catch (err) {
      const apiErr = err as ApiError
      setServerError(apiErr.detail ?? apiErr.title ?? 'Erro ao cadastrar.')
    }
  }

  return (
    <div className="flex min-h-screen items-center justify-center bg-slate-100 px-4 py-10">
      <div className="w-full max-w-lg space-y-6">
        <div className="flex flex-col items-center text-center">
          <img src="/assets/logo-horizontal.png" alt="HL Soft" className="h-14 w-auto object-contain" />
          <h1 className="mt-3 text-xl font-bold text-nex-dark">Criar conta no HL Finance</h1>
          <p className="text-xs text-slate-500">Cadastre seu usuário e sua primeira empresa</p>
        </div>

        <Card>
          <CardContent>
            <form onSubmit={handleSubmit(onSubmit)} className="space-y-4">
              {serverError && (
                <div className="rounded-md border border-red-200 bg-red-50 px-3 py-2 text-xs text-red-800">
                  {serverError}
                </div>
              )}

              <div className="grid gap-4 sm:grid-cols-2">
                <InputField label="Nome completo" error={errors.fullName?.message} {...register('fullName')} />
                <InputField label="E-mail" type="email" error={errors.email?.message} {...register('email')} />
              </div>

              <InputField label="Senha (mín. 8 caracteres)" type="password" error={errors.password?.message} {...register('password')} />

              <div className="border-t border-slate-100 pt-3">
                <p className="mb-3 text-xs font-semibold uppercase tracking-wider text-slate-500">
                  Dados da Empresa
                </p>
                <div className="space-y-3">
                  <InputField label="Nome empresarial / Razão social" error={errors.companyLegalName?.message} {...register('companyLegalName')} />
                  <div className="grid gap-4 sm:grid-cols-2">
                    <InputField label="Nome fantasia (opcional)" error={errors.companyTradeName?.message} {...register('companyTradeName')} />
                    <InputField label="CNPJ ou CPF" error={errors.companyDocument?.message} {...register('companyDocument')} />
                  </div>
                </div>
              </div>

              <Button type="submit" variant="accent" className="w-full" disabled={isSubmitting}>
                {isSubmitting ? 'Criando conta...' : 'Criar conta e acessar'}
              </Button>
            </form>

            <div className="mt-5 border-t border-slate-100 pt-4 text-center text-xs text-slate-600">
              Já possui conta?{' '}
              <Link to="/login" className="font-semibold text-hl-blue hover:underline">
                Voltar para o login
              </Link>
            </div>
          </CardContent>
        </Card>
      </div>
    </div>
  )
}

export function ForgotPasswordPage() {
  const [email, setEmail] = useState('')
  const [sent, setSent] = useState(false)
  const [loading, setLoading] = useState(false)

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setLoading(true)
    try {
      await apiRequest('/auth/forgot-password', {
        method: 'POST',
        body: JSON.stringify({ email }),
      }, true)
      setSent(true)
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="flex min-h-screen items-center justify-center bg-slate-100 px-4 py-10">
      <div className="w-full max-w-md space-y-6">
        <div className="flex flex-col items-center text-center">
          <img src="/assets/logo-horizontal.png" alt="HL Soft" className="h-14 w-auto object-contain" />
          <h1 className="mt-3 text-xl font-bold text-nex-dark">Recuperar senha</h1>
        </div>
        <Card>
          <CardContent>
            {sent ? (
              <div className="space-y-4 text-center">
                <p className="text-sm text-slate-700">
                  Se o e-mail estiver cadastrado, enviamos as instruções para redefinir sua senha.
                </p>
                <Link to="/login" className="inline-block text-xs font-semibold text-hl-blue hover:underline">
                  Voltar ao login
                </Link>
              </div>
            ) : (
              <form onSubmit={handleSubmit} className="space-y-4">
                <InputField
                  label="E-mail cadastrado"
                  type="email"
                  required
                  value={email}
                  onChange={(e) => setEmail(e.target.value)}
                />
                <Button type="submit" variant="accent" className="w-full" disabled={loading}>
                  {loading ? 'Enviando...' : 'Solicitar recuperação'}
                </Button>
                <div className="text-center">
                  <Link to="/login" className="text-xs font-medium text-slate-500 hover:underline">
                    Voltar ao login
                  </Link>
                </div>
              </form>
            )}
          </CardContent>
        </Card>
      </div>
    </div>
  )
}
