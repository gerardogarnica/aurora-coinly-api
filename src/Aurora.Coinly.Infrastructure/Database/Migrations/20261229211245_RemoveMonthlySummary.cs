using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aurora.Coinly.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class RemoveMonthlySummary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "monthly_summaries",
                schema: "coinly");

            migrationBuilder.DropIndex(
                name: "ix_transactions_user_id_payment_date",
                schema: "coinly",
                table: "transactions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "monthly_summaries",
                schema: "coinly",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    currency_code = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    month = table.Column<int>(type: "integer", nullable: false),
                    total_expense = table.Column<decimal>(type: "numeric(9,2)", nullable: false),
                    total_income = table.Column<decimal>(type: "numeric(9,2)", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_monthly_summaries", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_transactions_user_id_payment_date",
                schema: "coinly",
                table: "transactions",
                columns: new[] { "user_id", "payment_date" });
        }
    }
}
