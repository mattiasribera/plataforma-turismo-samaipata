-- Restore CapaMapa: "Samaipata - Scz" (Turismo)
-- Backup created: 2026-07-10
-- To restore, run:
--   docker exec -i samaipata-db-dev psql -U postgres -d SamaipataDB < restore-capa-samaipata-scz.sql
-- Or via pgadmin query tool.

-- Check if already exists and delete first (optional)
-- DELETE FROM "CapasMapa" WHERE "Nombre" = 'Samaipata - Scz' AND "Tipo" = 'Turismo';

-- Insert or update
INSERT INTO "CapasMapa" ("Id", "Nombre", "Tipo", "GeoJsonData", "Visible", "CreatedAt", "UpdatedAt")
SELECT '0acfd802-4476-4a12-9051-a1730bd3ff35', 'Samaipata - Scz', 'Turismo',
       pg_read_file('/docker-entrypoint-initdb.d/samaipata-scz-turismo.geojson')::jsonb,
       true, NOW(), NOW()
WHERE NOT EXISTS (SELECT 1 FROM "CapasMapa" WHERE "Id" = '0acfd802-4476-4a12-9051-a1730bd3ff35');

-- Alternative: if the above doesn't work (file permissions), use this instead:
-- UPDATE "CapasMapa" SET "GeoJsonData" = '<paste geojson here>'::jsonb WHERE "Id" = '0acfd802-4476-4a12-9051-a1730bd3ff35';

-- Verify
SELECT "Id", "Nombre", "Tipo", "CreatedAt", pg_column_size("GeoJsonData") as bytes FROM "CapasMapa" WHERE "Id" = '0acfd802-4476-4a12-9051-a1730bd3ff35';
