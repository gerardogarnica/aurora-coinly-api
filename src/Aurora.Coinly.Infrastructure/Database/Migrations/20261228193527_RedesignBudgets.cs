using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aurora.Coinly.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class RedesignBudgets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_budgets_categories_category_id",
                schema: "coinly",
                table: "budgets");

            migrationBuilder.DropTable(
                name: "budget_transactions",
                schema: "coinly");

            migrationBuilder.DropTable(
                name: "budget_periods",
                schema: "coinly");

            migrationBuilder.DropColumn(
                name: "frequency",
                schema: "coinly",
                table: "budgets");

            migrationBuilder.DropColumn(
                name: "year",
                schema: "coinly",
                table: "budgets");

            migrationBuilder.RenameColumn(
                name: "category_id",
                schema: "coinly",
                table: "budgets",
                newName: "subcategory_id");

            migrationBuilder.RenameIndex(
                name: "ix_budgets_category_id",
                schema: "coinly",
                table: "budgets",
                newName: "ix_budgets_subcategory_id");

            migrationBuilder.AddColumn<string>(
                name: "budget_type",
                schema: "coinly",
                table: "subcategories",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "last_month",
                schema: "coinly",
                table: "budgets",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "start_month",
                schema: "coinly",
                table: "budgets",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.CreateTable(
                name: "annual_goals",
                schema: "coinly",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    subcategory_id = table.Column<Guid>(type: "uuid", nullable: false),
                    spent_before = table.Column<decimal>(type: "numeric(9,2)", nullable: false),
                    spent_before_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    start_month = table.Column<DateOnly>(type: "date", nullable: false),
                    last_month = table.Column<DateOnly>(type: "date", nullable: true),
                    created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_annual_goals", x => x.id);
                    table.ForeignKey(
                        name: "fk_annual_goals_subcategories_subcategory_id",
                        column: x => x.subcategory_id,
                        principalSchema: "coinly",
                        principalTable: "subcategories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "budget_amounts",
                schema: "coinly",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_month = table.Column<DateOnly>(type: "date", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(9,2)", nullable: false),
                    amount_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    budget_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_budget_amounts", x => x.id);
                    table.ForeignKey(
                        name: "fk_budget_amounts_budgets_budget_id",
                        column: x => x.budget_id,
                        principalSchema: "coinly",
                        principalTable: "budgets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "expected_incomes",
                schema: "coinly",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    start_month = table.Column<DateOnly>(type: "date", nullable: false),
                    last_month = table.Column<DateOnly>(type: "date", nullable: true),
                    created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_expected_incomes", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "savings_contributions",
                schema: "coinly",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    wallet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    start_month = table.Column<DateOnly>(type: "date", nullable: false),
                    last_month = table.Column<DateOnly>(type: "date", nullable: true),
                    created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_savings_contributions", x => x.id);
                    table.ForeignKey(
                        name: "fk_savings_contributions_wallets_wallet_id",
                        column: x => x.wallet_id,
                        principalSchema: "coinly",
                        principalTable: "wallets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "annual_goal_amounts",
                schema: "coinly",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_month = table.Column<DateOnly>(type: "date", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(9,2)", nullable: false),
                    amount_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    annual_goal_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_annual_goal_amounts", x => x.id);
                    table.ForeignKey(
                        name: "fk_annual_goal_amounts_annual_goals_annual_goal_id",
                        column: x => x.annual_goal_id,
                        principalSchema: "coinly",
                        principalTable: "annual_goals",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "expected_income_amounts",
                schema: "coinly",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_month = table.Column<DateOnly>(type: "date", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(9,2)", nullable: false),
                    amount_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    expected_income_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_expected_income_amounts", x => x.id);
                    table.ForeignKey(
                        name: "fk_expected_income_amounts_expected_incomes_expected_income_id",
                        column: x => x.expected_income_id,
                        principalSchema: "coinly",
                        principalTable: "expected_incomes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "savings_contribution_amounts",
                schema: "coinly",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_month = table.Column<DateOnly>(type: "date", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(9,2)", nullable: false),
                    amount_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    savings_contribution_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_savings_contribution_amounts", x => x.id);
                    table.ForeignKey(
                        name: "fk_savings_contribution_amounts_savings_contributions_savings_",
                        column: x => x.savings_contribution_id,
                        principalSchema: "coinly",
                        principalTable: "savings_contributions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_budgets_user_id",
                schema: "coinly",
                table: "budgets",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_annual_goal_amounts_annual_goal_id_from_month",
                schema: "coinly",
                table: "annual_goal_amounts",
                columns: new[] { "annual_goal_id", "from_month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_annual_goals_subcategory_id",
                schema: "coinly",
                table: "annual_goals",
                column: "subcategory_id");

            migrationBuilder.CreateIndex(
                name: "ix_annual_goals_user_id",
                schema: "coinly",
                table: "annual_goals",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_budget_amounts_budget_id_from_month",
                schema: "coinly",
                table: "budget_amounts",
                columns: new[] { "budget_id", "from_month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_expected_income_amounts_expected_income_id_from_month",
                schema: "coinly",
                table: "expected_income_amounts",
                columns: new[] { "expected_income_id", "from_month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_expected_incomes_user_id",
                schema: "coinly",
                table: "expected_incomes",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_savings_contribution_amounts_savings_contribution_id_from_m",
                schema: "coinly",
                table: "savings_contribution_amounts",
                columns: new[] { "savings_contribution_id", "from_month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_savings_contributions_user_id",
                schema: "coinly",
                table: "savings_contributions",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_savings_contributions_wallet_id",
                schema: "coinly",
                table: "savings_contributions",
                column: "wallet_id");

            migrationBuilder.AddForeignKey(
                name: "fk_budgets_subcategories_subcategory_id",
                schema: "coinly",
                table: "budgets",
                column: "subcategory_id",
                principalSchema: "coinly",
                principalTable: "subcategories",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_budgets_subcategories_subcategory_id",
                schema: "coinly",
                table: "budgets");

            migrationBuilder.DropTable(
                name: "annual_goal_amounts",
                schema: "coinly");

            migrationBuilder.DropTable(
                name: "budget_amounts",
                schema: "coinly");

            migrationBuilder.DropTable(
                name: "expected_income_amounts",
                schema: "coinly");

            migrationBuilder.DropTable(
                name: "savings_contribution_amounts",
                schema: "coinly");

            migrationBuilder.DropTable(
                name: "annual_goals",
                schema: "coinly");

            migrationBuilder.DropTable(
                name: "expected_incomes",
                schema: "coinly");

            migrationBuilder.DropTable(
                name: "savings_contributions",
                schema: "coinly");

            migrationBuilder.DropIndex(
                name: "ix_budgets_user_id",
                schema: "coinly",
                table: "budgets");

            migrationBuilder.DropColumn(
                name: "budget_type",
                schema: "coinly",
                table: "subcategories");

            migrationBuilder.DropColumn(
                name: "last_month",
                schema: "coinly",
                table: "budgets");

            migrationBuilder.DropColumn(
                name: "start_month",
                schema: "coinly",
                table: "budgets");

            migrationBuilder.RenameColumn(
                name: "subcategory_id",
                schema: "coinly",
                table: "budgets",
                newName: "category_id");

            migrationBuilder.RenameIndex(
                name: "ix_budgets_subcategory_id",
                schema: "coinly",
                table: "budgets",
                newName: "ix_budgets_category_id");

            migrationBuilder.AddColumn<string>(
                name: "frequency",
                schema: "coinly",
                table: "budgets",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "year",
                schema: "coinly",
                table: "budgets",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "budget_periods",
                schema: "coinly",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    budget_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    limit_amount = table.Column<decimal>(type: "numeric(9,2)", nullable: false),
                    limit_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    period_end = table.Column<DateOnly>(type: "date", nullable: false),
                    period_start = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_budget_periods", x => x.id);
                    table.ForeignKey(
                        name: "fk_budget_periods_budgets_budget_id",
                        column: x => x.budget_id,
                        principalSchema: "coinly",
                        principalTable: "budgets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "budget_transactions",
                schema: "coinly",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    budget_period_id = table.Column<Guid>(type: "uuid", nullable: false),
                    transaction_date = table.Column<DateOnly>(type: "date", nullable: false),
                    transaction_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount_amount = table.Column<decimal>(type: "numeric(9,2)", nullable: false),
                    amount_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_budget_transactions", x => x.id);
                    table.ForeignKey(
                        name: "fk_budget_transactions_budget_periods_budget_period_id",
                        column: x => x.budget_period_id,
                        principalSchema: "coinly",
                        principalTable: "budget_periods",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_budget_periods_budget_id",
                schema: "coinly",
                table: "budget_periods",
                column: "budget_id");

            migrationBuilder.CreateIndex(
                name: "ix_budget_transactions_budget_period_id",
                schema: "coinly",
                table: "budget_transactions",
                column: "budget_period_id");

            migrationBuilder.CreateIndex(
                name: "ix_budget_transactions_transaction_id",
                schema: "coinly",
                table: "budget_transactions",
                column: "transaction_id");

            migrationBuilder.AddForeignKey(
                name: "fk_budgets_categories_category_id",
                schema: "coinly",
                table: "budgets",
                column: "category_id",
                principalSchema: "coinly",
                principalTable: "categories",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
