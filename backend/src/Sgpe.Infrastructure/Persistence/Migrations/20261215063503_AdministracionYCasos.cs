using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Sgpe.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdministracionYCasos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Activo",
                table: "Psicologos",
                type: "boolean",
                nullable: false,
                defaultValue: true); // las cuentas existentes siguen activas

            migrationBuilder.AddColumn<DateTime>(
                name: "BloqueadoHasta",
                table: "Psicologos",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CreadoPor",
                table: "Psicologos",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "DebeCambiarPassword",
                table: "Psicologos",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "IntentosFallidos",
                table: "Psicologos",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Roles",
                table: "Psicologos",
                type: "integer",
                nullable: false,
                defaultValue: 1); // Rol.Psicologo: las cuentas existentes siguen siendo psicólogos

            migrationBuilder.AddColumn<DateTime>(
                name: "UltimoLoginEn",
                table: "Psicologos",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Casos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PacienteId = table.Column<int>(type: "integer", nullable: false),
                    PsicologoId = table.Column<int>(type: "integer", nullable: false),
                    Motivo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Urgencia = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Asunto = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Autogestionado = table.Column<bool>(type: "boolean", nullable: false),
                    ReunionEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Resultado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    CreadoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CerradoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Casos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Casos_Pacientes_PacienteId",
                        column: x => x.PacienteId,
                        principalTable: "Pacientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Casos_Psicologos_PsicologoId",
                        column: x => x.PsicologoId,
                        principalTable: "Psicologos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EventosAuditoria",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Fecha = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ActorId = table.Column<int>(type: "integer", nullable: true),
                    Contexto = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Accion = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    EntidadTipo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    EntidadId = table.Column<int>(type: "integer", nullable: true),
                    Detalle = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Ip = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventosAuditoria", x => x.Id);
                });

            // Los accesos de lectura del expediente pasan a la auditoría general antes de eliminar la tabla.
            migrationBuilder.Sql("""
                INSERT INTO "EventosAuditoria" ("Fecha", "ActorId", "Contexto", "Accion", "EntidadTipo", "EntidadId", "Detalle", "Ip")
                SELECT "Fecha", "PsicologoId", 'psicologo', "Accion",
                       CASE WHEN "EntradaId" IS NULL THEN 'Paciente' ELSE 'Entrada' END,
                       COALESCE("EntradaId", "PacienteId"), NULL, NULL
                FROM "Accesos"
                ORDER BY "Id";
                """);

            migrationBuilder.DropTable(
                name: "Accesos");

            migrationBuilder.CreateTable(
                name: "CasoEventos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CasoId = table.Column<int>(type: "integer", nullable: false),
                    Fecha = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ActorId = table.Column<int>(type: "integer", nullable: false),
                    Tipo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Texto = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CasoEventos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CasoEventos_Casos_CasoId",
                        column: x => x.CasoId,
                        principalTable: "Casos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CasoEventos_CasoId_Fecha",
                table: "CasoEventos",
                columns: new[] { "CasoId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Casos_Estado_Urgencia",
                table: "Casos",
                columns: new[] { "Estado", "Urgencia" });

            migrationBuilder.CreateIndex(
                name: "IX_Casos_PacienteId",
                table: "Casos",
                column: "PacienteId");

            migrationBuilder.CreateIndex(
                name: "IX_Casos_PsicologoId",
                table: "Casos",
                column: "PsicologoId");

            migrationBuilder.CreateIndex(
                name: "IX_EventosAuditoria_ActorId_Fecha",
                table: "EventosAuditoria",
                columns: new[] { "ActorId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_EventosAuditoria_Fecha",
                table: "EventosAuditoria",
                column: "Fecha");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CasoEventos");

            migrationBuilder.DropTable(
                name: "EventosAuditoria");

            migrationBuilder.DropTable(
                name: "Casos");

            migrationBuilder.DropColumn(
                name: "Activo",
                table: "Psicologos");

            migrationBuilder.DropColumn(
                name: "BloqueadoHasta",
                table: "Psicologos");

            migrationBuilder.DropColumn(
                name: "CreadoPor",
                table: "Psicologos");

            migrationBuilder.DropColumn(
                name: "DebeCambiarPassword",
                table: "Psicologos");

            migrationBuilder.DropColumn(
                name: "IntentosFallidos",
                table: "Psicologos");

            migrationBuilder.DropColumn(
                name: "Roles",
                table: "Psicologos");

            migrationBuilder.DropColumn(
                name: "UltimoLoginEn",
                table: "Psicologos");

            migrationBuilder.CreateTable(
                name: "Accesos",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Accion = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    EntradaId = table.Column<int>(type: "integer", nullable: true),
                    Fecha = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PacienteId = table.Column<int>(type: "integer", nullable: false),
                    PsicologoId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Accesos", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Accesos_PsicologoId_Fecha",
                table: "Accesos",
                columns: new[] { "PsicologoId", "Fecha" });
        }
    }
}
