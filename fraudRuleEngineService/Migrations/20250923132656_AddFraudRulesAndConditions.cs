using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace fraudRuleEngineService.Migrations
{
    /// <inheritdoc />
    public partial class AddFraudRulesAndConditions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:comparison_operator", "equals,not_equals,greater_than,less_than,greater_than_or_equal,less_than_or_equal,contains,not_contains,in,not_in")
                .Annotation("Npgsql:Enum:fraud_risk_level", "low,medium,high,critical")
                .Annotation("Npgsql:Enum:fraud_status", "pending,approved,rejected,under_review")
                .Annotation("Npgsql:Enum:logical_operator", "and,or")
                .OldAnnotation("Npgsql:Enum:fraud_risk_level", "low,medium,high,critical")
                .OldAnnotation("Npgsql:Enum:fraud_status", "pending,approved,rejected,under_review");

            migrationBuilder.CreateTable(
                name: "fraud_rules",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    is_enabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    risk_level = table.Column<int>(type: "integer", nullable: false),
                    priority = table.Column<int>(type: "integer", nullable: false, defaultValue: 1)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fraud_rules", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "rule_conditions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    field = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    @operator = table.Column<int>(name: "operator", type: "integer", nullable: false),
                    value = table.Column<string>(type: "jsonb", nullable: false),
                    logical_operator = table.Column<int>(type: "integer", nullable: true),
                    fraud_rule_id = table.Column<string>(type: "character varying(50)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rule_conditions", x => x.id);
                    table.ForeignKey(
                        name: "FK_rule_conditions_fraud_rules_fraud_rule_id",
                        column: x => x.fraud_rule_id,
                        principalTable: "fraud_rules",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_fraud_rules_is_enabled",
                table: "fraud_rules",
                column: "is_enabled");

            migrationBuilder.CreateIndex(
                name: "ix_fraud_rules_priority",
                table: "fraud_rules",
                column: "priority");

            migrationBuilder.CreateIndex(
                name: "ix_fraud_rules_risk_level",
                table: "fraud_rules",
                column: "risk_level");

            migrationBuilder.CreateIndex(
                name: "ix_rule_conditions_field",
                table: "rule_conditions",
                column: "field");

            migrationBuilder.CreateIndex(
                name: "IX_rule_conditions_fraud_rule_id",
                table: "rule_conditions",
                column: "fraud_rule_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "rule_conditions");

            migrationBuilder.DropTable(
                name: "fraud_rules");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:fraud_risk_level", "low,medium,high,critical")
                .Annotation("Npgsql:Enum:fraud_status", "pending,approved,rejected,under_review")
                .OldAnnotation("Npgsql:Enum:comparison_operator", "equals,not_equals,greater_than,less_than,greater_than_or_equal,less_than_or_equal,contains,not_contains,in,not_in")
                .OldAnnotation("Npgsql:Enum:fraud_risk_level", "low,medium,high,critical")
                .OldAnnotation("Npgsql:Enum:fraud_status", "pending,approved,rejected,under_review")
                .OldAnnotation("Npgsql:Enum:logical_operator", "and,or");
        }
    }
}
