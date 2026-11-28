-- ════════════════════════════════════════════════════════════
-- SamaipataTurismo — Development Database Initialization
-- ════════════════════════════════════════════════════════════
-- This script runs on first startup to create test data

-- Enable PostGIS extension
CREATE EXTENSION IF NOT EXISTS postgis;

-- Check if tables exist (skip if already initialized)
-- Users table (for auth)
CREATE TABLE IF NOT EXISTS "Users" (
    "Id" uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    "Email" varchar(255) NOT NULL UNIQUE,
    "PasswordHash" varchar(255) NOT NULL,
    "Role" varchar(50) NOT NULL DEFAULT 'User',
    "CreatedAt" timestamp with time zone DEFAULT NOW(),
    "UpdatedAt" timestamp with time zone DEFAULT NOW()
);

-- Atractivos (tourist attractions)
CREATE TABLE IF NOT EXISTS "Atractivos" (
    "Id" uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    "Nombre" varchar(255) NOT NULL,
    "Descripcion" text,
    "Categoria" varchar(100),
    "Direccion" varchar(500),
    "Ubicacion" geography(Point, 4326),
    "Horario" varchar(255),
    "Precio" decimal(10,2),
    "Telefono" varchar(50),
    "Website" varchar(500),
    "Activo" boolean DEFAULT true,
    "CreatedAt" timestamp with time zone DEFAULT NOW(),
    "UpdatedAt" timestamp with time zone DEFAULT NOW()
);

-- Servicios (services: hotels, restaurants, etc.)
CREATE TABLE IF NOT EXISTS "Servicios" (
    "Id" uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    "Nombre" varchar(255) NOT NULL,
    "Descripcion" text,
    "Tipo" varchar(100) NOT NULL,
    "Direccion" varchar(500),
    "Ubicacion" geography(Point, 4326),
    "Horario" varchar(255),
    "Precio" decimal(10,2),
    "Telefono" varchar(50),
    "Website" varchar(500),
    "Activo" boolean DEFAULT true,
    "CreatedAt" timestamp with time zone DEFAULT NOW(),
    "UpdatedAt" timestamp with time zone DEFAULT NOW()
);

-- IncidentesCarretera (road incidents)
CREATE TABLE IF NOT EXISTS "IncidentesCarretera" (
    "Id" uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    "Titulo" varchar(255) NOT NULL,
    "Descripcion" text,
    "Tipo" varchar(50) NOT NULL,
    "Ubicacion" geography(Point, 4326),
    "NivelAlerta" int DEFAULT 1,
    "Estado" varchar(50) DEFAULT 'Activo',
    "ReportadoPor" varchar(255),
    "FechaReporte" timestamp with time zone DEFAULT NOW(),
    "FechaActualizacion" timestamp with time zone DEFAULT NOW()
);

-- Configuracion (site configuration)
CREATE TABLE IF NOT EXISTS "Configuracion" (
    "Id" uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    "Clave" varchar(255) NOT NULL UNIQUE,
    "Valor" text,
    "UpdatedAt" timestamp with time zone DEFAULT NOW()
);

-- Insert sample test data if tables are empty
-- Sample tourist attractions
INSERT INTO "Atractivos" ("Nombre", "Descripcion", "Categoria", "Direccion", "Ubicacion", "Activo")
SELECT 'El Fuerte de Samaipata', 'UNESCO World Heritage site - Pre-Columbian archaeological complex', 'Sitio Arqueologico', 'Samaipata', ST_SetSRID(ST_MakePoint(-63.82, -18.17), 4326), true)
WHERE NOT EXISTS (SELECT 1 FROM "Atractivos" WHERE "Nombre" = 'El Fuerte de Samaipata');

INSERT INTO "Atractivos" ("Nombre", "Descripcion", "Categoria", "Direccion", "Ubicacion", "Activo")
SELECT 'Cascadas de El Palacio', 'Beautiful waterfall in the cloud forest', 'Naturaleza', 'El Palacito', ST_SetSRID(ST_MakePoint(-63.75, -18.20), 4326), true)
WHERE NOT EXISTS (SELECT 1 FROM "Atractivos" WHERE "Nombre" = 'Cascadas de El Palacio');

INSERT INTO "Atractivos" ("Nombre", "Descripcion", "Categoria", "Direccion", "Ubicacion", "Activo")
SELECT 'Mirador de la Cruz', 'Panoramic view point overlooking the valley', 'Mirador', 'Samaipata', ST_SetSRID(ST_MakePoint(-63.82, -18.16), 4326), true)
WHERE NOT EXISTS (SELECT 1 FROM "Atractivos" WHERE "Nombre" = 'Mirador de la Cruz');

-- Sample services
INSERT INTO "Servicios" ("Nombre", "Descripcion", "Tipo", "Direccion", "Ubicacion", "Activo")
SELECT 'Hostal Casa de Piedra', 'Charming colonial-style hostel in town center', 'Alojamiento', 'Plaza Central', ST_SetSRID(ST_MakePoint(-63.82, -18.17), 4326), true)
WHERE NOT EXISTS (SELECT 1 FROM "Servicios" WHERE "Nombre" = 'Hostal Casa de Piedra');

INSERT INTO "Servicios" ("Nombre", "Descripcion", "Tipo", "Direccion", "Ubicacion", "Activo")
SELECT 'Restaurant El Mirador', 'Local cuisine with mountain views', 'Restaurante', 'Main Road', ST_SetSRID(ST_MakePoint(-63.81, -18.17), 4326), true)
WHERE NOT EXISTS (SELECT 1 FROM "Servicios" WHERE "Nombre" = 'Restaurant El Mirador');

-- Sample road incidents
INSERT INTO "IncidentesCarretera" ("Titulo", "Descripcion", "Tipo", "Ubicacion", "NivelAlerta", "Estado")
SELECT 'Mantenimiento de Carretera', 'Road maintenance work in progress', 'Mantenimiento', ST_SetSRID(ST_MakePoint(-63.85, -18.15), 4326), 1, 'Activo')
WHERE NOT EXISTS (SELECT 1 FROM "IncidentesCarretera" WHERE "Titulo" = 'Mantenimiento de Carretera');

-- Default config
INSERT INTO "Configuracion" ("Clave", "Valor")
SELECT 'SiteName', 'Samaipata Turismo'
WHERE NOT EXISTS (SELECT 1 FROM "Configuracion" WHERE "Clave" = 'SiteName');

INSERT INTO "Configuracion" ("Clave", "Valor")
SELECT 'MaintenanceMode', 'false'
WHERE NOT EXISTS (SELECT 1 FROM "Configuracion" WHERE "Clave" = 'MaintenanceMode');

-- Grant permissions
GRANT ALL PRIVILEGES ON ALL TABLES IN SCHEMA public TO postgres;
GRANT ALL PRIVILEGES ON ALL SEQUENCES IN SCHEMA public TO postgres;

-- Create indexes for spatial queries
CREATE INDEX IF NOT EXISTS idx_atractivos_ubicacion ON "Atractivos" USING gist("Ubicacion");
CREATE INDEX IF NOT EXISTS idx_servicios_ubicacion ON "Servicios" USING gist("Ubicacion");
CREATE INDEX IF NOT EXISTS idx_incidentes_ubicacion ON "IncidentesCarretera" USING gist("Ubicacion");

DO $$
BEGIN
    RAISE NOTICE 'Development database initialized successfully';
END $$;