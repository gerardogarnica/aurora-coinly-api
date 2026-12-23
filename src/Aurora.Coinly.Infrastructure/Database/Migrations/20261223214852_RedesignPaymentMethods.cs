using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aurora.Coinly.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class RedesignPaymentMethods : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_payment_methods_wallets_wallet_id",
                schema: "coinly",
                table: "payment_methods");

            migrationBuilder.DropColumn(
                name: "allow_recurring",
                schema: "coinly",
                table: "payment_methods");

            migrationBuilder.DropColumn(
                name: "auto_mark_as_paid",
                schema: "coinly",
                table: "payment_methods");

            migrationBuilder.DropColumn(
                name: "max_days_to_reverse",
                schema: "coinly",
                table: "payment_methods");

            migrationBuilder.RenameColumn(
                name: "is_deleted",
                schema: "coinly",
                table: "payment_methods",
                newName: "is_archived");

            migrationBuilder.RenameColumn(
                name: "deleted_on_utc",
                schema: "coinly",
                table: "payment_methods",
                newName: "archived_on_utc");

            migrationBuilder.AlterColumn<Guid>(
                name: "wallet_id",
                schema: "coinly",
                table: "payment_methods",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<string>(
                name: "type",
                schema: "coinly",
                table: "payment_methods",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "Immediate");

            migrationBuilder.CreateIndex(
                name: "ix_payment_methods_user_id",
                schema: "coinly",
                table: "payment_methods",
                column: "user_id");

            migrationBuilder.AddForeignKey(
                name: "fk_payment_methods_wallets_wallet_id",
                schema: "coinly",
                table: "payment_methods",
                column: "wallet_id",
                principalSchema: "coinly",
                principalTable: "wallets",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_payment_methods_wallets_wallet_id",
                schema: "coinly",
                table: "payment_methods");

            migrationBuilder.DropIndex(
                name: "ix_payment_methods_user_id",
                schema: "coinly",
                table: "payment_methods");

            migrationBuilder.DropColumn(
                name: "type",
                schema: "coinly",
                table: "payment_methods");

            migrationBuilder.RenameColumn(
                name: "is_archived",
                schema: "coinly",
                table: "payment_methods",
                newName: "is_deleted");

            migrationBuilder.RenameColumn(
                name: "archived_on_utc",
                schema: "coinly",
                table: "payment_methods",
                newName: "deleted_on_utc");

            migrationBuilder.AlterColumn<Guid>(
                name: "wallet_id",
                schema: "coinly",
                table: "payment_methods",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "allow_recurring",
                schema: "coinly",
                table: "payment_methods",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "auto_mark_as_paid",
                schema: "coinly",
                table: "payment_methods",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "max_days_to_reverse",
                schema: "coinly",
                table: "payment_methods",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddForeignKey(
                name: "fk_payment_methods_wallets_wallet_id",
                schema: "coinly",
                table: "payment_methods",
                column: "wallet_id",
                principalSchema: "coinly",
                principalTable: "wallets",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
