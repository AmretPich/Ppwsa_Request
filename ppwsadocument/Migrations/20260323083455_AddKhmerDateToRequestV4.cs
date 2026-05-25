using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ppwsadocument.Migrations
{
    /// <inheritdoc />
    public partial class AddKhmerDateToRequestV4 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "KhmerDate1",
                table: "Requests");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "KhmerDate1",
                table: "Requests",
                type: "TEXT",
                nullable: true);
        }
    }
}
