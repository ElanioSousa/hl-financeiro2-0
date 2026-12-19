export type TenantRole = 1 | 2 | 3 | 4 // 1=Owner, 2=Admin, 3=Operator, 4=Viewer
export type AccountType = 1 | 2 | 3 | 4 // 1=Checking, 2=Cash, 3=Savings, 4=Other
export type CategoryType = 1 | 2 // 1=Income, 2=Expense
export type ContactType = 1 | 2 | 3 // 1=Customer, 2=Supplier, 3=Both
export type TitleType = 1 | 2 // 1=Payable, 2=Receivable
export type TitleStatus = 1 | 2 | 3 | 4 | 5 // 1=Pending, 2=PartiallyPaid, 3=Paid, 4=Overdue, 5=Canceled
export type PaymentMethod = 1 | 2 | 3 | 4 | 5 | 6 | 7
export type TransactionType = 1 | 2 // 1=Inflow, 2=Outflow
export type TransactionOrigin = 1 | 2 | 3 | 4 | 5 | 6 | 7
export type RecurrenceFrequency = 1 | 2 | 3 // 1=Weekly, 2=Monthly, 3=Yearly

export interface TenantSummary {
  id: string
  legalName: string
  tradeName: string
  document: string
  role: TenantRole
}

export interface UserProfile {
  id: string
  fullName: string
  email: string
  tenants: TenantSummary[]
}

export interface AuthResponse {
  accessToken: string
  refreshToken: string
  expiresInSeconds: number
  user: UserProfile
}

export interface TenantDetail {
  id: string
  legalName: string
  tradeName: string
  document: string
  phone?: string
  email?: string
  address?: string
  city?: string
  state?: string
  zipCode?: string
  currency: string
  timezone: string
  currentUserRole: TenantRole
}

export interface TenantMember {
  userId: string
  fullName: string
  email: string
  role: TenantRole
  isActive: boolean
}

export interface FinancialAccount {
  id: string
  name: string
  accountType: AccountType
  bankName?: string
  agency?: string
  accountIdentifier?: string
  initialBalance: number
  initialBalanceDate: string
  currentBalance: number
  isActive: boolean
}

export interface Category {
  id: string
  name: string
  type: CategoryType
  isSystem: boolean
  isActive: boolean
}

export interface Contact {
  id: string
  name: string
  document?: string
  contactType: ContactType
  phone?: string
  email?: string
  address?: string
  notes?: string
  isActive: boolean
}

export interface TitleSettlement {
  id: string
  financialAccountId: string
  financialAccountName: string
  amount: number
  settlementDate: string
  paymentMethod: PaymentMethod
  notes?: string
  isReversed: boolean
  reversedAt?: string
  reversalReason?: string
  createdAt: string
}

export interface FinancialTitle {
  id: string
  titleType: TitleType
  description: string
  contactId?: string
  contactName?: string
  categoryId: string
  categoryName: string
  defaultAccountId?: string
  amount: number
  paidAmount: number
  remainingAmount: number
  issueDate: string
  dueDate: string
  status: TitleStatus
  installmentGroupId?: string
  installmentNumber: number
  installmentTotal: number
  recurrenceRuleId?: string
  notes?: string
  settlements: TitleSettlement[]
}

export interface PagedResult<T> {
  items: T[]
  totalCount: number
  page: number
  pageSize: number
}

export interface TransactionItem {
  id: string
  financialAccountId: string
  accountName: string
  transactionType: TransactionType
  originType: TransactionOrigin
  originId: string
  amount: number
  transactionDate: string
  description: string
  transferGroupId?: string
  createdAt: string
}

export interface CashFlowPoint {
  date: string
  inflows: number
  outflows: number
  netFlow: number
}

export interface DashboardSummary {
  availableBalance: number
  realizedIncome: number
  realizedExpense: number
  periodResult: number
  predictedIncome: number
  predictedExpense: number
  payablePendingTotal: number
  receivablePendingTotal: number
  overduePayableTotal: number
  overdueReceivableTotal: number
  cashFlowSeries: CashFlowPoint[]
  recentTransactions: TransactionItem[]
}

export interface CategoryReportItem {
  categoryId: string
  categoryName: string
  type: CategoryType
  predictedAmount: number
  realizedAmount: number
}

export interface PendingTitleReportItem {
  id: string
  titleType: TitleType
  description: string
  contactName?: string
  categoryName: string
  dueDate: string
  amount: number
  paidAmount: number
  remainingAmount: number
  isOverdue: boolean
}

export interface IncomeStatement {
  startDate: string
  endDate: string
  accrualIncome: number
  accrualExpense: number
  accrualResult: number
  cashIncome: number
  cashExpense: number
  cashResult: number
}
