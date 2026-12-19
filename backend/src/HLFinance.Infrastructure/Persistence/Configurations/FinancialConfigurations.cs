using HLFinance.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HLFinance.Infrastructure.Persistence.Configurations;

public sealed class FinancialAccountConfiguration : IEntityTypeConfiguration<FinancialAccount>
{
    public void Configure(EntityTypeBuilder<FinancialAccount> builder)
    {
        builder.ToTable("financial_accounts");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.AccountType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.BankName).HasMaxLength(120);
        builder.Property(x => x.Agency).HasMaxLength(20);
        builder.Property(x => x.AccountIdentifier).HasMaxLength(50);
        builder.Property(x => x.InitialBalance).HasPrecision(18, 2);
        builder.Property(x => x.CurrentBalance).HasPrecision(18, 2);
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasIndex(x => new { x.TenantId, x.IsActive });
    }
}

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.Type, x.IsActive });
    }
}

public sealed class ContactConfiguration : IEntityTypeConfiguration<Contact>
{
    public void Configure(EntityTypeBuilder<Contact> builder)
    {
        builder.ToTable("contacts");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(180).IsRequired();
        builder.Property(x => x.Document).HasMaxLength(20);
        builder.Property(x => x.ContactType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(30);
        builder.Property(x => x.Email).HasMaxLength(200);
        builder.Property(x => x.Address).HasMaxLength(300);
        builder.Property(x => x.Notes).HasMaxLength(500);

        builder.HasIndex(x => new { x.TenantId, x.ContactType, x.IsActive });
        builder.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class RecurrenceRuleConfiguration : IEntityTypeConfiguration<RecurrenceRule>
{
    public void Configure(EntityTypeBuilder<RecurrenceRule> builder)
    {
        builder.ToTable("recurrence_rules");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TitleType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Frequency).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.IsActive, x.NextRunDate });
    }
}

public sealed class FinancialTitleConfiguration : IEntityTypeConfiguration<FinancialTitle>
{
    public void Configure(EntityTypeBuilder<FinancialTitle> builder)
    {
        builder.ToTable("financial_titles");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TitleType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(250).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.PaidAmount).HasPrecision(18, 2);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(1000);

        builder.HasIndex(x => new { x.TenantId, x.TitleType, x.Status, x.DueDate });
        builder.HasIndex(x => new { x.TenantId, x.InstallmentGroupId });

        builder.HasOne(x => x.Contact).WithMany().HasForeignKey(x => x.ContactId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.DefaultAccount).WithMany().HasForeignKey(x => x.DefaultAccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.RecurrenceRule).WithMany().HasForeignKey(x => x.RecurrenceRuleId).OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class TitleSettlementConfiguration : IEntityTypeConfiguration<TitleSettlement>
{
    public void Configure(EntityTypeBuilder<TitleSettlement> builder)
    {
        builder.ToTable("title_settlements");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.PaymentMethod).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.Property(x => x.ReversalReason).HasMaxLength(500);

        builder.HasIndex(x => new { x.TenantId, x.TitleId });
        builder.HasIndex(x => new { x.TenantId, x.SettlementDate });

        builder.HasOne(x => x.Title).WithMany(t => t.Settlements).HasForeignKey(x => x.TitleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.FinancialAccount).WithMany().HasForeignKey(x => x.FinancialAccountId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class FinancialTransactionConfiguration : IEntityTypeConfiguration<FinancialTransaction>
{
    public void Configure(EntityTypeBuilder<FinancialTransaction> builder)
    {
        builder.ToTable("financial_transactions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TransactionType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.OriginType).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.Description).HasMaxLength(300).IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.FinancialAccountId, x.TransactionDate });
        builder.HasIndex(x => new { x.TenantId, x.TransactionDate });
        builder.HasIndex(x => new { x.TenantId, x.TransferGroupId });

        builder.HasOne(x => x.FinancialAccount)
            .WithMany(a => a.Transactions)
            .HasForeignKey(x => x.FinancialAccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.ToTable("idempotency_records");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.IdempotencyKey).HasMaxLength(128).IsRequired();
        builder.Property(x => x.Endpoint).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ResponseBody).HasColumnType("text").IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.IdempotencyKey, x.Endpoint }).IsUnique();
    }
}
