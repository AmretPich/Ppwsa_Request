using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ppwsadocument.Migrations
{
    /// <inheritdoc />
    public partial class AddUserIdToRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "KhmerDate",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "KhmerDate1",
                table: "Requests");

            migrationBuilder.AlterColumn<string>(
                name: "FaNumber",
                table: "Requests",
                type: "TEXT",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 50);

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "Requests",
                type: "TEXT",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UserId",
                table: "Requests");

            migrationBuilder.AlterColumn<string>(
                name: "FaNumber",
                table: "Requests",
                type: "TEXT",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "KhmerDate",
                table: "Requests",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "KhmerDate1",
                table: "Requests",
                type: "TEXT",
                nullable: true);
        }
    }
}
