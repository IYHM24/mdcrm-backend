using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EntityF.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Informe",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Poliza = table.Column<int>(type: "integer", nullable: true),
                    Asegurado = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    CC = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: true),
                    Prima = table.Column<int>(type: "integer", nullable: true),
                    Observacion = table.Column<string>(type: "text", nullable: true),
                    Datacredito = table.Column<string>(type: "text", nullable: true),
                    Cifin = table.Column<string>(type: "text", nullable: true),
                    Fch_Inicio = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Informe", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Informe");
        }
    }
}
