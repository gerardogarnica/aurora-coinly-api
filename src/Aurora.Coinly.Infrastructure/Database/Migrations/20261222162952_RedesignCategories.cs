using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Aurora.Coinly.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class RedesignCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Subcategories table
            migrationBuilder.CreateTable(
                name: "subcategories",
                schema: "coinly",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    category_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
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

            migrationBuilder.CreateIndex(
                name: "ix_subcategories_category_id",
                schema: "coinly",
                table: "subcategories",
                column: "category_id");

            // 2. Category icon; existing rows get "tag"
            migrationBuilder.AddColumn<string>(
                name: "icon",
                schema: "coinly",
                table: "categories",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "tag");

            migrationBuilder.Sql("ALTER TABLE coinly.categories ALTER COLUMN icon DROP DEFAULT;");

            // 3. Archive replaces delete: deleted categories stay archived
            migrationBuilder.RenameColumn(
                name: "is_deleted",
                schema: "coinly",
                table: "categories",
                newName: "is_archived");

            migrationBuilder.RenameColumn(
                name: "deleted_on_utc",
                schema: "coinly",
                table: "categories",
                newName: "archived_on_utc");

            // 4. One "General" subcategory per existing category
            migrationBuilder.Sql("""
                INSERT INTO coinly.subcategories (id, category_id, name, is_archived, created_on_utc)
                SELECT gen_random_uuid(), c.id, 'General', false, c.created_on_utc
                FROM coinly.categories c;
                """);

            // 5. Transactions point to the "General" subcategory of their category
            migrationBuilder.AddColumn<Guid>(
                name: "subcategory_id",
                schema: "coinly",
                table: "transactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE coinly.transactions t
                SET subcategory_id = s.id
                FROM coinly.subcategories s
                WHERE s.category_id = t.category_id;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "subcategory_id",
                schema: "coinly",
                table: "transactions",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.DropForeignKey(
                name: "fk_transactions_categories_category_id",
                schema: "coinly",
                table: "transactions");

            migrationBuilder.DropIndex(
                name: "ix_transactions_category_id",
                schema: "coinly",
                table: "transactions");

            migrationBuilder.DropColumn(
                name: "category_id",
                schema: "coinly",
                table: "transactions");

            migrationBuilder.CreateIndex(
                name: "ix_transactions_subcategory_id",
                schema: "coinly",
                table: "transactions",
                column: "subcategory_id");

            migrationBuilder.AddForeignKey(
                name: "fk_transactions_subcategories_subcategory_id",
                schema: "coinly",
                table: "transactions",
                column: "subcategory_id",
                principalSchema: "coinly",
                principalTable: "subcategories",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            // 6. Removed columns and the user index
            migrationBuilder.DropColumn(
                name: "group",
                schema: "coinly",
                table: "categories");

            migrationBuilder.DropColumn(
                name: "max_days_to_reverse",
                schema: "coinly",
                table: "categories");

            migrationBuilder.CreateIndex(
                name: "ix_categories_user_id",
                schema: "coinly",
                table: "categories",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_categories_user_id",
                schema: "coinly",
                table: "categories");

            migrationBuilder.AddColumn<string>(
                name: "group",
                schema: "coinly",
                table: "categories",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "Other");

            migrationBuilder.AddColumn<int>(
                name: "max_days_to_reverse",
                schema: "coinly",
                table: "categories",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql("""
                ALTER TABLE coinly.categories ALTER COLUMN "group" DROP DEFAULT;
                ALTER TABLE coinly.categories ALTER COLUMN max_days_to_reverse DROP DEFAULT;
                """);

            // Transactions go back to the category of their subcategory
            migrationBuilder.AddColumn<Guid>(
                name: "category_id",
                schema: "coinly",
                table: "transactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE coinly.transactions t
                SET category_id = s.category_id
                FROM coinly.subcategories s
                WHERE s.id = t.subcategory_id;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "category_id",
                schema: "coinly",
                table: "transactions",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.DropForeignKey(
                name: "fk_transactions_subcategories_subcategory_id",
                schema: "coinly",
                table: "transactions");

            migrationBuilder.DropIndex(
                name: "ix_transactions_subcategory_id",
                schema: "coinly",
                table: "transactions");

            migrationBuilder.DropColumn(
                name: "subcategory_id",
                schema: "coinly",
                table: "transactions");

            migrationBuilder.CreateIndex(
                name: "ix_transactions_category_id",
                schema: "coinly",
                table: "transactions",
                column: "category_id");

            migrationBuilder.AddForeignKey(
                name: "fk_transactions_categories_category_id",
                schema: "coinly",
                table: "transactions",
                column: "category_id",
                principalSchema: "coinly",
                principalTable: "categories",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.RenameColumn(
                name: "is_archived",
                schema: "coinly",
                table: "categories",
                newName: "is_deleted");

            migrationBuilder.RenameColumn(
                name: "archived_on_utc",
                schema: "coinly",
                table: "categories",
                newName: "deleted_on_utc");

            migrationBuilder.DropColumn(
                name: "icon",
                schema: "coinly",
                table: "categories");

            migrationBuilder.DropTable(
                name: "subcategories",
                schema: "coinly");
        }
    }
}
