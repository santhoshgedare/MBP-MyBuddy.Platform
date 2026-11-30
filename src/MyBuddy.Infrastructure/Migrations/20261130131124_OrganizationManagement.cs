using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyBuddy.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class OrganizationManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                schema: "Organization",
                table: "Tenants",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                schema: "Identity",
                table: "TenantMemberships",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RowVersion",
                schema: "Organization",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                schema: "Identity",
                table: "TenantMemberships");
        }
    }
}
