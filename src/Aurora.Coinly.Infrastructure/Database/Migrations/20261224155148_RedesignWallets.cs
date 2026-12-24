using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aurora.Coinly.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class RedesignWallets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. A single balance: what was available plus what was saved
            migrationBuilder.Sql("UPDATE coinly.wallets SET available_amount = available_amount + savings_amount;");

            migrationBuilder.DropColumn(
                name: "savings_amount",
                schema: "coinly",
                table: "wallets");

            migrationBuilder.DropColumn(
                name: "savings_amount_currency",
                schema: "coinly",
                table: "wallets");

            migrationBuilder.RenameColumn(
                name: "available_amount",
                schema: "coinly",
                table: "wallets",
                newName: "balance");

            migrationBuilder.RenameColumn(
                name: "available_amount_currency",
                schema: "coinly",
                table: "wallets",
                newName: "balance_currency");

            // 2. Archive replaces delete: deleted wallets stay archived
            migrationBuilder.RenameColumn(
                name: "is_deleted",
                schema: "coinly",
                table: "wallets",
                newName: "is_archived");

            migrationBuilder.RenameColumn(
                name: "deleted_on_utc",
                schema: "coinly",
                table: "wallets",
                newName: "archived_on_utc");

            // 3. The old types (Bank, Cash, EMoney) no longer exist: every wallet is for daily use
            migrationBuilder.Sql("UPDATE coinly.wallets SET type = 'Daily';");

            migrationBuilder.AddColumn<string>(
                name: "purpose",
                schema: "coinly",
                table: "wallets",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "icon",
                schema: "coinly",
                table: "wallets",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "wallet");

            migrationBuilder.Sql("ALTER TABLE coinly.wallets ALTER COLUMN icon DROP DEFAULT;");

            migrationBuilder.CreateIndex(
                name: "ix_wallets_user_id",
                schema: "coinly",
                table: "wallets",
                column: "user_id");

            // 4. Signed amounts and the new operation types. Savings assignments never changed the total
            migrationBuilder.Sql("""
                DELETE FROM coinly.wallet_history
                WHERE type IN ('AssignedToSavings', 'AssignedToAvailable');

                UPDATE coinly.wallet_history
                SET amount = -amount
                WHERE type = 'Withdrawal';

                UPDATE coinly.wallet_history
                SET type = CASE
                    WHEN type = 'Created' THEN 'InitialBalance'
                    WHEN transaction_id IS NULL THEN 'Transfer'
                    WHEN type = 'Deposit' THEN 'Income'
                    ELSE 'Expense'
                END;
                """);

            migrationBuilder.DropColumn(
                name: "available_balance_amount",
                schema: "coinly",
                table: "wallet_history");

            migrationBuilder.DropColumn(
                name: "available_balance_currency",
                schema: "coinly",
                table: "wallet_history");

            migrationBuilder.DropColumn(
                name: "savings_balance_amount",
                schema: "coinly",
                table: "wallet_history");

            migrationBuilder.DropColumn(
                name: "savings_balance_currency",
                schema: "coinly",
                table: "wallet_history");

            migrationBuilder.AddColumn<Guid>(
                name: "counterpart_wallet_id",
                schema: "coinly",
                table: "wallet_history",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_wallet_history_counterpart_wallet_id",
                schema: "coinly",
                table: "wallet_history",
                column: "counterpart_wallet_id");

            migrationBuilder.AddForeignKey(
                name: "fk_wallet_history_wallets_counterpart_wallet_id",
                schema: "coinly",
                table: "wallet_history",
                column: "counterpart_wallet_id",
                principalSchema: "coinly",
                principalTable: "wallets",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // 5. Monthly savings are gone until the dashboard redesign
            migrationBuilder.DropColumn(
                name: "savings",
                schema: "coinly",
                table: "monthly_summaries");

            // 6. The types of these events no longer exist, so their pending messages can't be read
            migrationBuilder.Sql("""
                DELETE FROM coinly.outbox_messages
                WHERE NOT is_processed
                AND type IN ('WalletSavingsUpdatedEvent', 'WalletBalanceUpdatedEvent');
                """);
        }

        // Gives the previous version a schema and values it can read. It doesn't bring back the split between
        // available and savings, the original wallet types, the monthly savings or the deleted rows
        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "savings",
                schema: "coinly",
                table: "monthly_summaries",
                type: "numeric(9,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.DropForeignKey(
                name: "fk_wallet_history_wallets_counterpart_wallet_id",
                schema: "coinly",
                table: "wallet_history");

            migrationBuilder.DropIndex(
                name: "ix_wallet_history_counterpart_wallet_id",
                schema: "coinly",
                table: "wallet_history");

            migrationBuilder.DropColumn(
                name: "counterpart_wallet_id",
                schema: "coinly",
                table: "wallet_history");

            migrationBuilder.Sql("""
                UPDATE coinly.wallet_history
                SET type = CASE
                        WHEN type = 'InitialBalance' THEN 'Created'
                        WHEN amount < 0 THEN 'Withdrawal'
                        ELSE 'Deposit'
                    END,
                    amount = abs(amount);
                """);

            migrationBuilder.AddColumn<decimal>(
                name: "available_balance_amount",
                schema: "coinly",
                table: "wallet_history",
                type: "numeric(9,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "available_balance_currency",
                schema: "coinly",
                table: "wallet_history",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "savings_balance_amount",
                schema: "coinly",
                table: "wallet_history",
                type: "numeric(9,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "savings_balance_currency",
                schema: "coinly",
                table: "wallet_history",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("""
                UPDATE coinly.wallet_history
                SET available_balance_currency = amount_currency,
                    savings_balance_currency = amount_currency;
                """);

            migrationBuilder.DropIndex(
                name: "ix_wallets_user_id",
                schema: "coinly",
                table: "wallets");

            migrationBuilder.DropColumn(
                name: "icon",
                schema: "coinly",
                table: "wallets");

            migrationBuilder.DropColumn(
                name: "purpose",
                schema: "coinly",
                table: "wallets");

            migrationBuilder.Sql("UPDATE coinly.wallets SET type = 'Bank';");

            migrationBuilder.RenameColumn(
                name: "is_archived",
                schema: "coinly",
                table: "wallets",
                newName: "is_deleted");

            migrationBuilder.RenameColumn(
                name: "archived_on_utc",
                schema: "coinly",
                table: "wallets",
                newName: "deleted_on_utc");

            migrationBuilder.RenameColumn(
                name: "balance",
                schema: "coinly",
                table: "wallets",
                newName: "available_amount");

            migrationBuilder.RenameColumn(
                name: "balance_currency",
                schema: "coinly",
                table: "wallets",
                newName: "available_amount_currency");

            migrationBuilder.AddColumn<decimal>(
                name: "savings_amount",
                schema: "coinly",
                table: "wallets",
                type: "numeric(9,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "savings_amount_currency",
                schema: "coinly",
                table: "wallets",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("UPDATE coinly.wallets SET savings_amount_currency = available_amount_currency;");
        }
    }
}
