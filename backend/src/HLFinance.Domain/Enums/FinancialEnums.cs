namespace HLFinance.Domain.Enums;

public enum AccountType
{
    Checking = 1,
    Cash = 2,
    Savings = 3,
    Other = 4
}

public enum CategoryType
{
    Income = 1,
    Expense = 2
}

public enum ContactType
{
    Customer = 1,
    Supplier = 2,
    Both = 3
}

public enum TitleType
{
    Payable = 1,
    Receivable = 2
}

public enum TitleStatus
{
    Pending = 1,
    PartiallyPaid = 2,
    Paid = 3,
    Overdue = 4,
    Canceled = 5
}

public enum PaymentMethod
{
    Cash = 1,
    Pix = 2,
    BankTransfer = 3,
    DebitCard = 4,
    CreditCard = 5,
    Boleto = 6,
    Other = 7
}

public enum TransactionType
{
    Inflow = 1,
    Outflow = 2
}

public enum TransactionOrigin
{
    PayableSettlement = 1,
    ReceivableSettlement = 2,
    TransferOut = 3,
    TransferIn = 4,
    BalanceAdjustment = 5,
    Reversal = 6,
    InitialBalance = 7
}

public enum RecurrenceFrequency
{
    Weekly = 1,
    Monthly = 2,
    Yearly = 3
}
