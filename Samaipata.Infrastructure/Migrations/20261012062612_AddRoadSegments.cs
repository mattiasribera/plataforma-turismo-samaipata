using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Samaipata.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRoadSegments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RoadSegments",
                columns: table => new
                {
                    ZonaId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Label = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false),
                    Geom = table.Column<LineString>(type: "geometry (LineString, 4326)", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoadSegments", x => x.ZonaId);
                });

            migrationBuilder.CreateTable(
                name: "RoadSegmentRevisions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ZonaId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    Geom = table.Column<LineString>(type: "geometry (LineString, 4326)", nullable: false),
                    Label = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoadSegmentRevisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RoadSegmentRevisions_RoadSegments_ZonaId",
                        column: x => x.ZonaId,
                        principalTable: "RoadSegments",
                        principalColumn: "ZonaId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RoadSegmentRevisions_ZonaId_Version",
                table: "RoadSegmentRevisions",
                columns: new[] { "ZonaId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RoadSegments_Geom_Spatial",
                table: "RoadSegments",
                column: "Geom")
                .Annotation("Npgsql:IndexMethod", "gist");

            migrationBuilder.CreateIndex(
                name: "IX_RoadSegments_Orden",
                table: "RoadSegments",
                column: "Orden");

            // Copy the exact RN7 drawing from the legacy text column. Every [lat, lng] double is kept as-is
            // (x = lng, y = lat) in its original order; nothing is rounded, simplified or reordered.
            // RutaTramos itself is left untouched. On an empty database this copies nothing.
            migrationBuilder.Sql(@"
INSERT INTO ""RoadSegments"" (""ZonaId"", ""Label"", ""Orden"", ""Geom"", ""Version"", ""CreatedAt"", ""UpdatedAt"", ""UpdatedBy"")
SELECT t.""ZonaId"", t.""Label"", t.""Orden"",
       ST_SetSRID(ST_MakeLine(ARRAY(
           SELECT ST_MakePoint((p.e->>1)::float8, (p.e->>0)::float8)
           FROM jsonb_array_elements(t.""CoordenadasJson""::jsonb) WITH ORDINALITY AS p(e, i)
           ORDER BY p.i)), 4326),
       1, t.""CreatedAt"", t.""UpdatedAt"", t.""CreatedBy""
FROM ""RutaTramos"" t
WHERE NOT t.""IsDeleted"";

INSERT INTO ""RoadSegmentRevisions"" (""ZonaId"", ""Version"", ""Geom"", ""Label"", ""Orden"", ""CreatedAt"", ""CreatedBy"")
SELECT s.""ZonaId"", 1, s.""Geom"", s.""Label"", s.""Orden"", now(), 'migration:AddRoadSegments'
FROM ""RoadSegments"" s;
");

            // Abort (and roll back) the migration unless every segment equals its source point by point.
            migrationBuilder.Sql(@"
DO $$
DECLARE
    source_count int;
    segment_count int;
    revision_count int;
    bad int;
BEGIN
    SELECT count(*) INTO source_count FROM ""RutaTramos"" WHERE NOT ""IsDeleted"";
    SELECT count(*) INTO segment_count FROM ""RoadSegments"";
    SELECT count(*) INTO revision_count FROM ""RoadSegmentRevisions"";
    IF segment_count <> source_count OR revision_count <> source_count THEN
        RAISE EXCEPTION 'AddRoadSegments: copied % segments and % revisions from % RutaTramos rows',
            segment_count, revision_count, source_count;
    END IF;

    SELECT count(*) INTO bad
    FROM ""RutaTramos"" t
    LEFT JOIN ""RoadSegments"" s ON s.""ZonaId"" = t.""ZonaId""
    WHERE NOT t.""IsDeleted""
      AND (s.""ZonaId"" IS NULL
           OR ST_SRID(s.""Geom"") <> 4326
           OR ST_NPoints(s.""Geom"") <> jsonb_array_length(t.""CoordenadasJson""::jsonb)
           OR s.""Label"" <> t.""Label"" OR s.""Orden"" <> t.""Orden"");
    IF bad > 0 THEN
        RAISE EXCEPTION 'AddRoadSegments: % segment(s) differ in point count, SRID, label or order', bad;
    END IF;

    SELECT count(*) INTO bad
    FROM ""RutaTramos"" t
    JOIN ""RoadSegments"" s ON s.""ZonaId"" = t.""ZonaId""
    CROSS JOIN LATERAL jsonb_array_elements(t.""CoordenadasJson""::jsonb) WITH ORDINALITY AS p(e, i)
    WHERE NOT t.""IsDeleted""
      AND (jsonb_array_length(p.e) <> 2
           OR ST_X(ST_PointN(s.""Geom"", p.i::int)) IS DISTINCT FROM (p.e->>1)::float8
           OR ST_Y(ST_PointN(s.""Geom"", p.i::int)) IS DISTINCT FROM (p.e->>0)::float8);
    IF bad > 0 THEN
        RAISE EXCEPTION 'AddRoadSegments: % coordinate(s) differ from RutaTramos.CoordenadasJson', bad;
    END IF;

    SELECT count(*) INTO bad
    FROM ""RoadSegmentRevisions"" r
    JOIN ""RoadSegments"" s ON s.""ZonaId"" = r.""ZonaId""
    WHERE NOT ST_OrderingEquals(r.""Geom"", s.""Geom"");
    IF bad > 0 THEN
        RAISE EXCEPTION 'AddRoadSegments: % revision geometry(ies) differ from their segment', bad;
    END IF;
END $$;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RoadSegmentRevisions");

            migrationBuilder.DropTable(
                name: "RoadSegments");
        }
    }
}
