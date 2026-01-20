using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EntityF.Migrations
{
    /// <inheritdoc />
    public partial class ClientEntityAdded : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Informe_Usuarios_CreatedByUserId",
                table: "Informe");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Informe",
                table: "Informe");

            migrationBuilder.RenameTable(
                name: "Informe",
                newName: "Informes");

            migrationBuilder.RenameIndex(
                name: "IX_Informe_CreatedByUserId",
                table: "Informes",
                newName: "IX_Informes_CreatedByUserId");

            migrationBuilder.AddColumn<int>(
                name: "ClientId",
                table: "Informes",
                type: "integer",
                nullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_Informes",
                table: "Informes",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "Clientes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Nombre = table.Column<string>(type: "text", nullable: false),
                    Apellido = table.Column<string>(type: "text", nullable: false),
                    Identificacion = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    Tipo_Identificacion = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Celular = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Correo = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true),
                    Celular_Alterno = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    Observacion = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Clientes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Informes_ClientId",
                table: "Informes",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_Identificacion_Unique",
                table: "Clientes",
                column: "Identificacion",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Informes_Clientes_ClientId",
                table: "Informes",
                column: "ClientId",
                principalTable: "Clientes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Informes_Usuarios_CreatedByUserId",
                table: "Informes",
                column: "CreatedByUserId",
                principalTable: "Usuarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Informes_Clientes_ClientId",
                table: "Informes");

            migrationBuilder.DropForeignKey(
                name: "FK_Informes_Usuarios_CreatedByUserId",
                table: "Informes");

            migrationBuilder.DropTable(
                name: "Clientes");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Informes",
                table: "Informes");

            migrationBuilder.DropIndex(
                name: "IX_Informes_ClientId",
                table: "Informes");

            migrationBuilder.DropColumn(
                name: "ClientId",
                table: "Informes");

            migrationBuilder.RenameTable(
                name: "Informes",
                newName: "Informe");

            migrationBuilder.RenameIndex(
                name: "IX_Informes_CreatedByUserId",
                table: "Informe",
                newName: "IX_Informe_CreatedByUserId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Informe",
                table: "Informe",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Informe_Usuarios_CreatedByUserId",
                table: "Informe",
                column: "CreatedByUserId",
                principalTable: "Usuarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
