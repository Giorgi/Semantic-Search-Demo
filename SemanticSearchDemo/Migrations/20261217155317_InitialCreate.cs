using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using Pgvector;

#nullable disable

namespace SemanticSearchDemo.Migrations;

/// <inheritdoc />
public partial class _20261217155317_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:PostgresExtension:vector", ",,");

        migrationBuilder.CreateTable(
            name: "NewsItems",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Link = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Headline = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Category = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                ShortDescription = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                Authors = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                Date = table.Column<DateOnly>(type: "date", nullable: false),
                Embedding = table.Column<Vector>(type: "vector(1536)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_NewsItems", x => x.Id);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "NewsItems");

        migrationBuilder.AlterDatabase()
            .OldAnnotation("Npgsql:PostgresExtension:vector", ",,");
    }
}
