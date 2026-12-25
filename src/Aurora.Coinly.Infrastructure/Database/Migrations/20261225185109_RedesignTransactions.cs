using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aurora.Coinly.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class RedesignTransactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "installment_number",
                schema: "coinly",
                table: "transactions");

            migrationBuilder.DropColumn(
                name: "description",
                schema: "coinly",
                table: "budget_transactions");

            migrationBuilder.RenameColumn(
                name: "removed_on_utc",
                schema: "coinly",
                table: "transactions",
                newName: "voided_on_utc");

            migrationBuilder.AddColumn<DateTime>(
                name: "updated_on_utc",
                schema: "coinly",
                table: "transactions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_transactions_user_id_payment_date",
                schema: "coinly",
                table: "transactions",
                columns: new[] { "user_id", "payment_date" });

            migrationBuilder.CreateIndex(
                name: "ix_transactions_user_id_transaction_date",
                schema: "coinly",
                table: "transactions",
                columns: new[] { "user_id", "transaction_date" });

            migrationBuilder.CreateIndex(
                name: "ix_budget_transactions_transaction_id",
                schema: "coinly",
                table: "budget_transactions",
                column: "transaction_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_transactions_user_id_payment_date",
                schema: "coinly",
                table: "transactions");

            migrationBuilder.DropIndex(
                name: "ix_transactions_user_id_transaction_date",
                schema: "coinly",
                table: "transactions");

            migrationBuilder.DropIndex(
                name: "ix_budget_transactions_transaction_id",
                schema: "coinly",
                table: "budget_transactions");

            migrationBuilder.DropColumn(
                name: "updated_on_utc",
                schema: "coinly",
                table: "transactions");

            migrationBuilder.RenameColumn(
                name: "voided_on_utc",
                schema: "coinly",
                table: "transactions",
                newName: "removed_on_utc");

            migrationBuilder.AddColumn<int>(
                name: "installment_number",
                schema: "coinly",
                table: "transactions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "description",
                schema: "coinly",
                table: "budget_transactions",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");
        }
    }
}
