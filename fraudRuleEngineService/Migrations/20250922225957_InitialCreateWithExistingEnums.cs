using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace fraudRuleEngineService.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreateWithExistingEnums : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "transactions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    account_id = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    merchant_id = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    merchant_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    transaction_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    location = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ip_address = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    device_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    metadata = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_transactions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "flagged_transactions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    transaction_id = table.Column<Guid>(type: "uuid", nullable: false),
                    triggered_rules = table.Column<string>(type: "jsonb", nullable: false),
                    risk_level = table.Column<int>(type: "integer", nullable: false),
                    flagged_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    review_notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    reviewed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    reviewed_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_flagged_transactions", x => x.id);
                    table.ForeignKey(
                        name: "FK_flagged_transactions_transactions_transaction_id",
                        column: x => x.transaction_id,
                        principalTable: "transactions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_flagged_transactions_flagged_at",
                table: "flagged_transactions",
                column: "flagged_at");

            migrationBuilder.CreateIndex(
                name: "ix_flagged_transactions_risk_level",
                table: "flagged_transactions",
                column: "risk_level");

            migrationBuilder.CreateIndex(
                name: "ix_flagged_transactions_status",
                table: "flagged_transactions",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_flagged_transactions_transaction_id",
                table: "flagged_transactions",
                column: "transaction_id");

            migrationBuilder.CreateIndex(
                name: "ix_transactions_account_id",
                table: "transactions",
                column: "account_id");

            migrationBuilder.CreateIndex(
                name: "ix_transactions_merchant_id",
                table: "transactions",
                column: "merchant_id");

            migrationBuilder.CreateIndex(
                name: "ix_transactions_timestamp",
                table: "transactions",
                column: "timestamp");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "flagged_transactions");

            migrationBuilder.DropTable(
                name: "transactions");
        }
    }
}
