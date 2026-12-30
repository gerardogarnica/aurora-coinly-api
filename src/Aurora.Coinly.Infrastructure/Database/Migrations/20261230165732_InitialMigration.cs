using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aurora.Coinly.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class InitialMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "coinly");

            migrationBuilder.CreateTable(
                name: "categories",
                schema: "coinly",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    icon = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    color = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    is_archived = table.Column<bool>(type: "boolean", nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    archived_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_categories", x => x.id);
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
                name: "outbox_messages",
                schema: "coinly",
                columns: table => new
                {
                    outbox_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    content = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    occurred_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_processed = table.Column<bool>(type: "boolean", nullable: false),
                    processed_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    error = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    attempts = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_outbox_messages", x => x.outbox_id);
                });

            migrationBuilder.CreateTable(
                name: "users",
                schema: "coinly",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    first_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    last_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    password_hash = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "wallets",
                schema: "coinly",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    balance = table.Column<decimal>(type: "numeric(9,2)", nullable: false),
                    balance_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    purpose = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    allow_negative = table.Column<bool>(type: "boolean", nullable: false),
                    icon = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    color = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    opened_on = table.Column<DateOnly>(type: "date", nullable: false),
                    last_operation_on = table.Column<DateOnly>(type: "date", nullable: false),
                    notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    is_archived = table.Column<bool>(type: "boolean", nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    archived_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wallets", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "subcategories",
                schema: "coinly",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    category_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    budget_type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    is_archived = table.Column<bool>(type: "boolean", nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    archived_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_subcategories", x => x.id);
                    table.ForeignKey(
                        name: "fk_subcategories_categories_category_id",
                        column: x => x.category_id,
                        principalSchema: "coinly",
                        principalTable: "categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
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
                name: "user_roles",
                schema: "coinly",
                columns: table => new
                {
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_roles", x => new { x.user_id, x.name });
                    table.ForeignKey(
                        name: "fk_user_roles_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "coinly",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_tokens",
                schema: "coinly",
                columns: table => new
                {
                    user_token_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    access_token_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    refresh_token_hash = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    access_token_expires_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    refresh_token_expires_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    issued_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_revoked = table.Column<bool>(type: "boolean", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_tokens", x => x.user_token_id);
                    table.ForeignKey(
                        name: "fk_user_tokens_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "coinly",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "payment_methods",
                schema: "coinly",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    is_default = table.Column<bool>(type: "boolean", nullable: false),
                    type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    wallet_id = table.Column<Guid>(type: "uuid", nullable: true),
                    statement_cutoff_day = table.Column<int>(type: "integer", nullable: true),
                    suggested_payment_day = table.Column<int>(type: "integer", nullable: true),
                    notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    is_archived = table.Column<bool>(type: "boolean", nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    archived_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_methods", x => x.id);
                    table.ForeignKey(
                        name: "fk_payment_methods_wallets_wallet_id",
                        column: x => x.wallet_id,
                        principalSchema: "coinly",
                        principalTable: "wallets",
                        principalColumn: "id");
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
                name: "wallet_history",
                schema: "coinly",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    wallet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    transaction_id = table.Column<Guid>(type: "uuid", nullable: true),
                    counterpart_wallet_id = table.Column<Guid>(type: "uuid", nullable: true),
                    type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    description = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    date = table.Column<DateOnly>(type: "date", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(9,2)", nullable: false),
                    amount_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wallet_history", x => x.id);
                    table.ForeignKey(
                        name: "fk_wallet_history_wallets_counterpart_wallet_id",
                        column: x => x.counterpart_wallet_id,
                        principalSchema: "coinly",
                        principalTable: "wallets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_wallet_history_wallets_wallet_id",
                        column: x => x.wallet_id,
                        principalSchema: "coinly",
                        principalTable: "wallets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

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
                name: "budgets",
                schema: "coinly",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    subcategory_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    start_month = table.Column<DateOnly>(type: "date", nullable: false),
                    last_month = table.Column<DateOnly>(type: "date", nullable: true),
                    created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_budgets", x => x.id);
                    table.ForeignKey(
                        name: "fk_budgets_subcategories_subcategory_id",
                        column: x => x.subcategory_id,
                        principalSchema: "coinly",
                        principalTable: "subcategories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "transactions",
                schema: "coinly",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    description = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    subcategory_id = table.Column<Guid>(type: "uuid", nullable: false),
                    transaction_date = table.Column<DateOnly>(type: "date", nullable: false),
                    max_payment_date = table.Column<DateOnly>(type: "date", nullable: false),
                    payment_date = table.Column<DateOnly>(type: "date", nullable: true),
                    amount = table.Column<decimal>(type: "numeric(9,2)", nullable: false),
                    amount_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    payment_method_id = table.Column<Guid>(type: "uuid", nullable: true),
                    wallet_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    paid_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    voided_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_transactions", x => x.id);
                    table.ForeignKey(
                        name: "fk_transactions_payment_methods_payment_method_id",
                        column: x => x.payment_method_id,
                        principalSchema: "coinly",
                        principalTable: "payment_methods",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_transactions_subcategories_subcategory_id",
                        column: x => x.subcategory_id,
                        principalSchema: "coinly",
                        principalTable: "subcategories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_transactions_wallets_wallet_id",
                        column: x => x.wallet_id,
                        principalSchema: "coinly",
                        principalTable: "wallets",
                        principalColumn: "id");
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
                name: "ix_budgets_subcategory_id",
                schema: "coinly",
                table: "budgets",
                column: "subcategory_id");

            migrationBuilder.CreateIndex(
                name: "ix_budgets_user_id",
                schema: "coinly",
                table: "budgets",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_categories_user_id",
                schema: "coinly",
                table: "categories",
                column: "user_id");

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
                name: "ix_payment_methods_user_id",
                schema: "coinly",
                table: "payment_methods",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_payment_methods_wallet_id",
                schema: "coinly",
                table: "payment_methods",
                column: "wallet_id");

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

            migrationBuilder.CreateIndex(
                name: "ix_subcategories_category_id",
                schema: "coinly",
                table: "subcategories",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ix_transactions_payment_method_id",
                schema: "coinly",
                table: "transactions",
                column: "payment_method_id");

            migrationBuilder.CreateIndex(
                name: "ix_transactions_subcategory_id",
                schema: "coinly",
                table: "transactions",
                column: "subcategory_id");

            migrationBuilder.CreateIndex(
                name: "ix_transactions_user_id_transaction_date",
                schema: "coinly",
                table: "transactions",
                columns: new[] { "user_id", "transaction_date" });

            migrationBuilder.CreateIndex(
                name: "ix_transactions_wallet_id",
                schema: "coinly",
                table: "transactions",
                column: "wallet_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_tokens_refresh_token_expires_on_utc",
                schema: "coinly",
                table: "user_tokens",
                column: "refresh_token_expires_on_utc");

            migrationBuilder.CreateIndex(
                name: "ix_user_tokens_refresh_token_hash",
                schema: "coinly",
                table: "user_tokens",
                column: "refresh_token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_user_tokens_user_id",
                schema: "coinly",
                table: "user_tokens",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_users_email",
                schema: "coinly",
                table: "users",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_wallet_history_counterpart_wallet_id",
                schema: "coinly",
                table: "wallet_history",
                column: "counterpart_wallet_id");

            migrationBuilder.CreateIndex(
                name: "ix_wallet_history_wallet_id",
                schema: "coinly",
                table: "wallet_history",
                column: "wallet_id");

            migrationBuilder.CreateIndex(
                name: "ix_wallets_user_id",
                schema: "coinly",
                table: "wallets",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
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
                name: "outbox_messages",
                schema: "coinly");

            migrationBuilder.DropTable(
                name: "savings_contribution_amounts",
                schema: "coinly");

            migrationBuilder.DropTable(
                name: "transactions",
                schema: "coinly");

            migrationBuilder.DropTable(
                name: "user_roles",
                schema: "coinly");

            migrationBuilder.DropTable(
                name: "user_tokens",
                schema: "coinly");

            migrationBuilder.DropTable(
                name: "wallet_history",
                schema: "coinly");

            migrationBuilder.DropTable(
                name: "annual_goals",
                schema: "coinly");

            migrationBuilder.DropTable(
                name: "budgets",
                schema: "coinly");

            migrationBuilder.DropTable(
                name: "expected_incomes",
                schema: "coinly");

            migrationBuilder.DropTable(
                name: "savings_contributions",
                schema: "coinly");

            migrationBuilder.DropTable(
                name: "payment_methods",
                schema: "coinly");

            migrationBuilder.DropTable(
                name: "users",
                schema: "coinly");

            migrationBuilder.DropTable(
                name: "subcategories",
                schema: "coinly");

            migrationBuilder.DropTable(
                name: "wallets",
                schema: "coinly");

            migrationBuilder.DropTable(
                name: "categories",
                schema: "coinly");
        }
    }
}
