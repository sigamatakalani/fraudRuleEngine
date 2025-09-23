using Microsoft.EntityFrameworkCore;
using fraudRuleEngineService.Models;
using System.Text.Json;

namespace fraudRuleEngineService.Data
{
    public class FraudEngineDbContext : DbContext
    {
        public FraudEngineDbContext(DbContextOptions<FraudEngineDbContext> options) : base(options) { }

        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<FlaggedTransaction> FlaggedTransactions { get; set; }
        public DbSet<FraudRule> FraudRules { get; set; }
        public DbSet<RuleCondition> RuleConditions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Transaction entity
            modelBuilder.Entity<Transaction>(entity =>
            {
                entity.HasKey(t => t.Id);
                entity.Property(t => t.AccountId).IsRequired().HasMaxLength(50);
                entity.Property(t => t.Amount).HasPrecision(18, 2);
                entity.Property(t => t.Currency).IsRequired().HasMaxLength(3);
                entity.Property(t => t.MerchantId).IsRequired().HasMaxLength(50);
                entity.Property(t => t.MerchantName).HasMaxLength(200);
                entity.Property(t => t.TransactionType).IsRequired().HasMaxLength(20);
                entity.Property(t => t.Location).HasMaxLength(200);
                entity.Property(t => t.IpAddress).HasMaxLength(45);
                entity.Property(t => t.DeviceId).HasMaxLength(100);
                
                // Configure JSON column for Metadata - PostgreSQL native JSON support
                entity.Property(t => t.Metadata)
                    .HasColumnType("jsonb")
                    .HasConversion(
                        v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                        v => JsonSerializer.Deserialize<Dictionary<string, object>>(v, (JsonSerializerOptions?)null) ?? new Dictionary<string, object>()
                    );

                // Configure table name in snake_case (PostgreSQL convention)
                entity.ToTable("transactions");

                // Indexes
                entity.HasIndex(t => t.AccountId).HasDatabaseName("ix_transactions_account_id");
                entity.HasIndex(t => t.Timestamp).HasDatabaseName("ix_transactions_timestamp");
                entity.HasIndex(t => t.MerchantId).HasDatabaseName("ix_transactions_merchant_id");

                // Configure column names in snake_case
                entity.Property(t => t.Id).HasColumnName("id");
                entity.Property(t => t.AccountId).HasColumnName("account_id");
                entity.Property(t => t.Amount).HasColumnName("amount");
                entity.Property(t => t.Currency).HasColumnName("currency");
                entity.Property(t => t.MerchantId).HasColumnName("merchant_id");
                entity.Property(t => t.MerchantName).HasColumnName("merchant_name");
                entity.Property(t => t.TransactionType).HasColumnName("transaction_type");
                entity.Property(t => t.Timestamp).HasColumnName("timestamp");
                entity.Property(t => t.Location).HasColumnName("location");
                entity.Property(t => t.IpAddress).HasColumnName("ip_address");
                entity.Property(t => t.DeviceId).HasColumnName("device_id");
                entity.Property(t => t.Metadata).HasColumnName("metadata");
            });

            // Configure FlaggedTransaction entity
            modelBuilder.Entity<FlaggedTransaction>(entity =>
            {
                entity.HasKey(ft => ft.Id);
                entity.HasOne(ft => ft.Transaction)
                    .WithMany()
                    .HasForeignKey(ft => ft.TransactionId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.Property(ft => ft.TriggeredRules)
                    .HasColumnType("jsonb")
                    .HasConversion(
                        v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                        v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null) ?? new List<string>()
                    );

                entity.Property(ft => ft.ReviewNotes).HasMaxLength(1000);
                entity.Property(ft => ft.ReviewedBy).HasMaxLength(100);

                // Configure table name in snake_case
                entity.ToTable("flagged_transactions");

                // Indexes
                entity.HasIndex(ft => ft.RiskLevel).HasDatabaseName("ix_flagged_transactions_risk_level");
                entity.HasIndex(ft => ft.Status).HasDatabaseName("ix_flagged_transactions_status");
                entity.HasIndex(ft => ft.FlaggedAt).HasDatabaseName("ix_flagged_transactions_flagged_at");

                // Configure column names in snake_case
                entity.Property(ft => ft.Id).HasColumnName("id");
                entity.Property(ft => ft.TransactionId).HasColumnName("transaction_id");
                entity.Property(ft => ft.TriggeredRules).HasColumnName("triggered_rules");
                entity.Property(ft => ft.RiskLevel).HasColumnName("risk_level");
                entity.Property(ft => ft.FlaggedAt).HasColumnName("flagged_at");
                entity.Property(ft => ft.Status).HasColumnName("status");
                entity.Property(ft => ft.ReviewNotes).HasColumnName("review_notes");
                entity.Property(ft => ft.ReviewedAt).HasColumnName("reviewed_at");
                entity.Property(ft => ft.ReviewedBy).HasColumnName("reviewed_by");
            });

            // Configure FraudRule entity
            modelBuilder.Entity<FraudRule>(entity =>
            {
                entity.HasKey(fr => fr.Id);
                entity.Property(fr => fr.Id).HasMaxLength(50);
                entity.Property(fr => fr.Name).IsRequired().HasMaxLength(200);
                entity.Property(fr => fr.Description).HasMaxLength(500);
                entity.Property(fr => fr.IsEnabled).HasDefaultValue(true);
                entity.Property(fr => fr.Priority).HasDefaultValue(1);

                // Configure one-to-many relationship with RuleCondition
                entity.HasMany(fr => fr.Conditions)
                    .WithOne()
                    .HasForeignKey("FraudRuleId")
                    .OnDelete(DeleteBehavior.Cascade);

                // Configure table name in snake_case
                entity.ToTable("fraud_rules");

                // Indexes
                entity.HasIndex(fr => fr.IsEnabled).HasDatabaseName("ix_fraud_rules_is_enabled");
                entity.HasIndex(fr => fr.Priority).HasDatabaseName("ix_fraud_rules_priority");
                entity.HasIndex(fr => fr.RiskLevel).HasDatabaseName("ix_fraud_rules_risk_level");

                // Configure column names in snake_case
                entity.Property(fr => fr.Id).HasColumnName("id");
                entity.Property(fr => fr.Name).HasColumnName("name");
                entity.Property(fr => fr.Description).HasColumnName("description");
                entity.Property(fr => fr.IsEnabled).HasColumnName("is_enabled");
                entity.Property(fr => fr.RiskLevel).HasColumnName("risk_level");
                entity.Property(fr => fr.Priority).HasColumnName("priority");
            });

            // Configure RuleCondition entity
            modelBuilder.Entity<RuleCondition>(entity =>
            {
                entity.HasKey(rc => rc.Id);
                entity.Property(rc => rc.Field).IsRequired().HasMaxLength(100);
                entity.Property(rc => rc.Value)
                    .HasColumnType("jsonb")
                    .HasConversion(
                        v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                        v => JsonSerializer.Deserialize<object>(v, (JsonSerializerOptions?)null) ?? new object()
                    );

                // Configure table name in snake_case
                entity.ToTable("rule_conditions");

                // Indexes
                entity.HasIndex(rc => rc.Field).HasDatabaseName("ix_rule_conditions_field");

                // Configure column names in snake_case
                entity.Property(rc => rc.Id).HasColumnName("id");
                entity.Property(rc => rc.Field).HasColumnName("field");
                entity.Property(rc => rc.Operator).HasColumnName("operator");
                entity.Property(rc => rc.Value).HasColumnName("value");
                entity.Property(rc => rc.LogicalOperator).HasColumnName("logical_operator");
                entity.Property<string>("FraudRuleId").HasColumnName("fraud_rule_id");
            });

            // Configure enum mappings for PostgreSQL
            modelBuilder.HasPostgresEnum<FraudRiskLevel>();
            modelBuilder.HasPostgresEnum<FraudStatus>();
            modelBuilder.HasPostgresEnum<ComparisonOperator>();
            modelBuilder.HasPostgresEnum<LogicalOperator>();
        }
    }
}