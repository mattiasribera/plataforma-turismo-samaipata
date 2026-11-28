using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Samaipata.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Baseline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:postgis", ",,");

            migrationBuilder.CreateTable(
                name: "AlertasLocales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Titulo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Descripcion = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Tipo = table.Column<int>(type: "integer", nullable: false),
                    Severidad = table.Column<int>(type: "integer", nullable: false),
                    ZonaAfectada = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    FechaInicio = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FechaFin = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Activa = table.Column<bool>(type: "boolean", nullable: false),
                    CreadaPor = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlertasLocales", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: true),
                    Email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Accion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Entidad = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    EntidadId = table.Column<Guid>(type: "uuid", nullable: true),
                    DetallesAntes = table.Column<string>(type: "text", nullable: true),
                    DetallesDespues = table.Column<string>(type: "text", nullable: true),
                    DireccionIp = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Navegador = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Resultado = table.Column<string>(type: "text", nullable: true),
                    EmailIntentado = table.Column<string>(type: "text", nullable: true),
                    MensajeError = table.Column<string>(type: "text", nullable: true),
                    Fecha = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BusquedasFallidas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Termino = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SessionId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    UserAgent = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    IpAddress = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Conteo = table.Column<int>(type: "integer", nullable: false),
                    Atendida = table.Column<bool>(type: "boolean", nullable: false),
                    FechaAtencion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NotasAdmin = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BusquedasFallidas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Categorias",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Icono = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Color = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    Tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    OrdenDisplay = table.Column<int>(type: "integer", nullable: false),
                    EsActiva = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categorias", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Contactos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "text", nullable: false),
                    Email = table.Column<string>(type: "text", nullable: false),
                    Telefono = table.Column<string>(type: "text", nullable: true),
                    Mensaje = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Contactos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DatosUtiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Categoria = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Titulo = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Descripcion = table.Column<string>(type: "text", nullable: true),
                    Valor = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Icono = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Telefono = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Latitud = table.Column<double>(type: "double precision", nullable: true),
                    Longitud = table.Column<double>(type: "double precision", nullable: true),
                    OrdenDisplay = table.Column<int>(type: "integer", nullable: false),
                    EsActivo = table.Column<bool>(type: "boolean", nullable: false),
                    EsEmergencia = table.Column<bool>(type: "boolean", nullable: false),
                    Ubicacion = table.Column<Point>(type: "geometry (Point, 4326)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DatosUtiles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EstadoCarretera",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    NivelAlerta = table.Column<int>(type: "integer", nullable: false),
                    MensajeDetalle = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    FechaActualizacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ActualizadoPor = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    TramosJson = table.Column<string>(type: "text", nullable: true),
                    TieneOverrideManual = table.Column<bool>(type: "boolean", nullable: false),
                    OverridePor = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    OverrideFecha = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    OverrideExpira = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    OverrideNivel = table.Column<int>(type: "integer", nullable: true),
                    OverrideZona = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    OverrideReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EstadoCarretera", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Etiquetas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Nombre = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Slug = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Etiquetas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "IncidentesCarretera",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Ruta = table.Column<string>(type: "text", nullable: false),
                    Tramo = table.Column<string>(type: "text", nullable: false),
                    Zona = table.Column<string>(type: "text", nullable: false),
                    Latitud = table.Column<decimal>(type: "numeric(10,7)", nullable: false),
                    Longitud = table.Column<decimal>(type: "numeric(10,7)", nullable: false),
                    Sector = table.Column<string>(type: "text", nullable: false),
                    ProgInicio = table.Column<string>(type: "text", nullable: false),
                    NivelAlerta = table.Column<int>(type: "integer", nullable: false),
                    Estado = table.Column<string>(type: "text", nullable: false),
                    Evento = table.Column<string>(type: "text", nullable: false),
                    Clima = table.Column<string>(type: "text", nullable: false),
                    HorarioCorte = table.Column<string>(type: "text", nullable: true),
                    Desvio = table.Column<string>(type: "text", nullable: true),
                    Descripcion = table.Column<string>(type: "text", nullable: true),
                    FotoUrl = table.Column<string>(type: "text", nullable: true),
                    FechaIncidente = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FechaActualizacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Fuente = table.Column<string>(type: "text", nullable: false),
                    IsManual = table.Column<bool>(type: "boolean", nullable: false),
                    CreadoPor = table.Column<string>(type: "text", nullable: true),
                    IdRegistroAbc = table.Column<int>(type: "integer", nullable: false),
                    Ubicacion = table.Column<Point>(type: "geometry (Point, 4326)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IncidentesCarretera", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Itinerarios",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Titulo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Slug = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    DescripcionCorta = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DescripcionLarga = table.Column<string>(type: "text", nullable: true),
                    ImagenPrincipal = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DuracionDias = table.Column<int>(type: "integer", nullable: true),
                    DuracionHoras = table.Column<int>(type: "integer", nullable: true),
                    Dificultad = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    PresupuestoAproximado = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    EsDestacado = table.Column<bool>(type: "boolean", nullable: false),
                    EsActivo = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Itinerarios", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MetricasVisita",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EntidadId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tipo = table.Column<string>(type: "text", nullable: false),
                    Accion = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MetricasVisita", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Noticias",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Titulo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Slug = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Resumen = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ContenidoHtml = table.Column<string>(type: "text", nullable: false),
                    FechaEvento = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ImagenPrincipalPublicId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ImagenPrincipalUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Noticias", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PlanViajes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DeviceToken = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanViajes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PortalConfig",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SeoTitulo = table.Column<string>(type: "text", nullable: true),
                    SeoDescripcion = table.Column<string>(type: "text", nullable: true),
                    SeoKeywords = table.Column<string>(type: "text", nullable: true),
                    OgImage = table.Column<string>(type: "text", nullable: true),
                    TwitterCard = table.Column<string>(type: "text", nullable: true),
                    GoogleAnalyticsId = table.Column<string>(type: "text", nullable: true),
                    MetaPixelId = table.Column<string>(type: "text", nullable: true),
                    ContactoEmail = table.Column<string>(type: "text", nullable: true),
                    ContactoTelefono = table.Column<string>(type: "text", nullable: true),
                    ContactoWhatsApp = table.Column<string>(type: "text", nullable: true),
                    RedesFacebook = table.Column<string>(type: "text", nullable: true),
                    RedesInstagram = table.Column<string>(type: "text", nullable: true),
                    RedesTwitter = table.Column<string>(type: "text", nullable: true),
                    RedesYoutube = table.Column<string>(type: "text", nullable: true),
                    FooterCopyright = table.Column<string>(type: "text", nullable: true),
                    FooterLinks = table.Column<string>(type: "text", nullable: true),
                    HeroImage1Url = table.Column<string>(type: "text", nullable: true),
                    HeroImage1PublicId = table.Column<string>(type: "text", nullable: true),
                    HeroImage2Url = table.Column<string>(type: "text", nullable: true),
                    HeroImage2PublicId = table.Column<string>(type: "text", nullable: true),
                    HeroImage3Url = table.Column<string>(type: "text", nullable: true),
                    HeroImage3PublicId = table.Column<string>(type: "text", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PortalConfig", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PuntosReferenciaAbc",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AbcId = table.Column<int>(type: "integer", nullable: false),
                    Nombre = table.Column<string>(type: "text", nullable: false),
                    Tipo = table.Column<int>(type: "integer", nullable: false),
                    Tramo = table.Column<string>(type: "text", nullable: true),
                    Ruta = table.Column<string>(type: "text", nullable: true),
                    Vigente = table.Column<bool>(type: "boolean", nullable: false),
                    Latitud = table.Column<decimal>(type: "numeric", nullable: false),
                    Longitud = table.Column<decimal>(type: "numeric", nullable: false),
                    FotoUrl = table.Column<string>(type: "text", nullable: true),
                    UltimaSincronizacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Ubicacion = table.Column<Point>(type: "geometry (Point, 4326)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PuntosReferenciaAbc", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PushNotificationLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Tipo = table.Column<string>(type: "text", nullable: false),
                    Titulo = table.Column<string>(type: "text", nullable: false),
                    Cuerpo = table.Column<string>(type: "text", nullable: true),
                    NivelAlerta = table.Column<int>(type: "integer", nullable: true),
                    Zona = table.Column<string>(type: "text", nullable: true),
                    Suscriptores = table.Column<int>(type: "integer", nullable: false),
                    Exitosos = table.Column<int>(type: "integer", nullable: false),
                    Fallidos = table.Column<int>(type: "integer", nullable: false),
                    CreadoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PushNotificationLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PushSubscriptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Endpoint = table.Column<string>(type: "text", nullable: false),
                    P256DH = table.Column<string>(type: "text", nullable: false),
                    Auth = table.Column<string>(type: "text", nullable: false),
                    ZonaPreferida = table.Column<string>(type: "text", nullable: true),
                    CreadoEn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UltimoEnvio = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    EnviosFallidos = table.Column<int>(type: "integer", nullable: false),
                    Activo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PushSubscriptions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RutaTramos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ZonaId = table.Column<string>(type: "text", nullable: false),
                    Label = table.Column<string>(type: "text", nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false),
                    CoordenadasJson = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RutaTramos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Traducciones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TablaRelacionada = table.Column<string>(type: "text", nullable: false),
                    RegistroId = table.Column<Guid>(type: "uuid", nullable: false),
                    Campo = table.Column<string>(type: "text", nullable: false),
                    Idioma = table.Column<string>(type: "text", nullable: false),
                    Valor = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Traducciones", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ubicaciones",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Slug = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Latitud = table.Column<double>(type: "double precision", nullable: true),
                    Longitud = table.Column<double>(type: "double precision", nullable: true),
                    Direccion = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ubicaciones", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    PasswordHash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Rol = table.Column<int>(type: "integer", nullable: false),
                    EsActivo = table.Column<bool>(type: "boolean", nullable: false),
                    LastLoginAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PlanViajeItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlanViajeId = table.Column<Guid>(type: "uuid", nullable: false),
                    AtractivoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false),
                    Visitado = table.Column<bool>(type: "boolean", nullable: false),
                    Notas = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanViajeItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlanViajeItems_PlanViajes_PlanViajeId",
                        column: x => x.PlanViajeId,
                        principalTable: "PlanViajes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Atractivos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UbicacionId = table.Column<Guid>(type: "uuid", nullable: true),
                    CategoriaId = table.Column<Guid>(type: "uuid", nullable: true),
                    Nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Slug = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Descripcion = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DescripcionLarga = table.Column<string>(type: "text", nullable: true),
                    Dificultad = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    MejorEpoca = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    PrecioAproximado = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    HorarioApertura = table.Column<TimeSpan>(type: "interval", nullable: true),
                    HorarioCierre = table.Column<TimeSpan>(type: "interval", nullable: true),
                    DiasAbiertoJson = table.Column<string>(type: "jsonb", nullable: true),
                    EquipamientoRecomendado = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    TelefonoEmergencia = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    Acceso = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    EsPatrimonio = table.Column<bool>(type: "boolean", nullable: false),
                    SeoTitle = table.Column<string>(type: "character varying(70)", maxLength: 70, nullable: true),
                    SeoDescription = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    SeoKeywords = table.Column<string>(type: "text", nullable: true),
                    EsDestacado = table.Column<bool>(type: "boolean", nullable: false),
                    Direccion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    WhatsApp = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    EsActivo = table.Column<bool>(type: "boolean", nullable: false),
                    Latitud = table.Column<double>(type: "double precision", nullable: true),
                    Longitud = table.Column<double>(type: "double precision", nullable: true),
                    NotaCierre = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Atractivos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Atractivos_Categorias_CategoriaId",
                        column: x => x.CategoriaId,
                        principalTable: "Categorias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Atractivos_Ubicaciones_UbicacionId",
                        column: x => x.UbicacionId,
                        principalTable: "Ubicaciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Servicios",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UbicacionId = table.Column<Guid>(type: "uuid", nullable: true),
                    CategoriaId = table.Column<Guid>(type: "uuid", nullable: true),
                    Subcategoria = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Slug = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Descripcion = table.Column<string>(type: "text", nullable: true),
                    PrecioDesde = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    PrecioHasta = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    HorarioAtencion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Direccion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    WhatsApp = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Telefono = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    EsDestacado = table.Column<bool>(type: "boolean", nullable: false),
                    EsActivo = table.Column<bool>(type: "boolean", nullable: false),
                    Latitud = table.Column<double>(type: "double precision", nullable: true),
                    Longitud = table.Column<double>(type: "double precision", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Servicios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Servicios_Categorias_CategoriaId",
                        column: x => x.CategoriaId,
                        principalTable: "Categorias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Servicios_Ubicaciones_UbicacionId",
                        column: x => x.UbicacionId,
                        principalTable: "Ubicaciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AtractivoEtiquetas",
                columns: table => new
                {
                    AtractivoId = table.Column<Guid>(type: "uuid", nullable: false),
                    EtiquetaId = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AtractivoEtiquetas", x => new { x.AtractivoId, x.EtiquetaId });
                    table.ForeignKey(
                        name: "FK_AtractivoEtiquetas_Atractivos_AtractivoId",
                        column: x => x.AtractivoId,
                        principalTable: "Atractivos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AtractivoEtiquetas_Etiquetas_EtiquetaId",
                        column: x => x.EtiquetaId,
                        principalTable: "Etiquetas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AtractivoImagenes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AtractivoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    PublicId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    UrlThumbnail = table.Column<string>(type: "text", nullable: true),
                    Alt = table.Column<string>(type: "text", nullable: true),
                    Orden = table.Column<int>(type: "integer", nullable: false),
                    EsPrincipal = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AtractivoImagenes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AtractivoImagenes_Atractivos_AtractivoId",
                        column: x => x.AtractivoId,
                        principalTable: "Atractivos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ItinerarioItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ItinerarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    DiaNumero = table.Column<int>(type: "integer", nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false),
                    Titulo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Descripcion = table.Column<string>(type: "text", nullable: true),
                    HoraInicio = table.Column<TimeSpan>(type: "interval", nullable: true),
                    HoraFin = table.Column<TimeSpan>(type: "interval", nullable: true),
                    AtractivoId = table.Column<Guid>(type: "uuid", nullable: true),
                    Notas = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItinerarioItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ItinerarioItems_Atractivos_AtractivoId",
                        column: x => x.AtractivoId,
                        principalTable: "Atractivos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ItinerarioItems_Itinerarios_ItinerarioId",
                        column: x => x.ItinerarioId,
                        principalTable: "Itinerarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Resenas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AtractivoId = table.Column<Guid>(type: "uuid", nullable: false),
                    NombreAutor = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PaisOrigen = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Puntuacion = table.Column<int>(type: "integer", nullable: false),
                    Comentario = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Idioma = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    EsAprobada = table.Column<bool>(type: "boolean", nullable: false),
                    FechaResena = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IpOrigen = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Resenas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Resenas_Atractivos_AtractivoId",
                        column: x => x.AtractivoId,
                        principalTable: "Atractivos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ServicioImagenes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ServicioId = table.Column<Guid>(type: "uuid", nullable: false),
                    Url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    PublicId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Alt = table.Column<string>(type: "text", nullable: true),
                    Orden = table.Column<int>(type: "integer", nullable: false),
                    EsPrincipal = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServicioImagenes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServicioImagenes_Servicios_ServicioId",
                        column: x => x.ServicioId,
                        principalTable: "Servicios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AlertasLocales_Activa",
                table: "AlertasLocales",
                column: "Activa");

            migrationBuilder.CreateIndex(
                name: "IX_AlertasLocales_FechaInicio",
                table: "AlertasLocales",
                column: "FechaInicio");

            migrationBuilder.CreateIndex(
                name: "IX_AlertasLocales_Severidad",
                table: "AlertasLocales",
                column: "Severidad");

            migrationBuilder.CreateIndex(
                name: "IX_AlertasLocales_Tipo",
                table: "AlertasLocales",
                column: "Tipo");

            migrationBuilder.CreateIndex(
                name: "IX_AlertasLocales_ZonaAfectada",
                table: "AlertasLocales",
                column: "ZonaAfectada");

            migrationBuilder.CreateIndex(
                name: "IX_AtractivoEtiquetas_EtiquetaId",
                table: "AtractivoEtiquetas",
                column: "EtiquetaId");

            migrationBuilder.CreateIndex(
                name: "IX_AtractivoImagenes_AtractivoId",
                table: "AtractivoImagenes",
                column: "AtractivoId");

            migrationBuilder.CreateIndex(
                name: "IX_Atractivos_CategoriaId",
                table: "Atractivos",
                column: "CategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_Atractivos_EsActivo",
                table: "Atractivos",
                column: "EsActivo");

            migrationBuilder.CreateIndex(
                name: "IX_Atractivos_EsActivo_EsDestacado",
                table: "Atractivos",
                columns: new[] { "EsActivo", "EsDestacado" });

            migrationBuilder.CreateIndex(
                name: "IX_Atractivos_EsPatrimonio",
                table: "Atractivos",
                column: "EsPatrimonio");

            migrationBuilder.CreateIndex(
                name: "IX_Atractivos_Nombre",
                table: "Atractivos",
                column: "Nombre");

            migrationBuilder.CreateIndex(
                name: "IX_Atractivos_Slug",
                table: "Atractivos",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Atractivos_UbicacionId",
                table: "Atractivos",
                column: "UbicacionId");

            migrationBuilder.CreateIndex(
                name: "IX_Categorias_EsActiva",
                table: "Categorias",
                column: "EsActiva");

            migrationBuilder.CreateIndex(
                name: "IX_Categorias_Nombre",
                table: "Categorias",
                column: "Nombre");

            migrationBuilder.CreateIndex(
                name: "IX_Categorias_Slug",
                table: "Categorias",
                column: "Slug");

            migrationBuilder.CreateIndex(
                name: "IX_Categorias_Tipo",
                table: "Categorias",
                column: "Tipo");

            migrationBuilder.CreateIndex(
                name: "IX_DatosUtiles_Categoria",
                table: "DatosUtiles",
                column: "Categoria");

            migrationBuilder.CreateIndex(
                name: "IX_DatosUtiles_EsActivo",
                table: "DatosUtiles",
                column: "EsActivo");

            migrationBuilder.CreateIndex(
                name: "IX_DatosUtiles_EsEmergencia",
                table: "DatosUtiles",
                column: "EsEmergencia");

            migrationBuilder.CreateIndex(
                name: "IX_DatosUtiles_Ubicacion_Spatial",
                table: "DatosUtiles",
                column: "Ubicacion")
                .Annotation("Npgsql:IndexMethod", "gist");

            migrationBuilder.CreateIndex(
                name: "IX_Etiquetas_Nombre",
                table: "Etiquetas",
                column: "Nombre");

            migrationBuilder.CreateIndex(
                name: "IX_Etiquetas_Slug",
                table: "Etiquetas",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IncidentesCarretera_Estado",
                table: "IncidentesCarretera",
                column: "Estado");

            migrationBuilder.CreateIndex(
                name: "IX_IncidentesCarretera_Evento",
                table: "IncidentesCarretera",
                column: "Evento");

            migrationBuilder.CreateIndex(
                name: "IX_IncidentesCarretera_FechaIncidente",
                table: "IncidentesCarretera",
                column: "FechaIncidente");

            migrationBuilder.CreateIndex(
                name: "IX_IncidentesCarretera_IdRegistroAbc",
                table: "IncidentesCarretera",
                column: "IdRegistroAbc",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IncidentesCarretera_NivelAlerta",
                table: "IncidentesCarretera",
                column: "NivelAlerta");

            migrationBuilder.CreateIndex(
                name: "IX_IncidentesCarretera_Ruta",
                table: "IncidentesCarretera",
                column: "Ruta");

            migrationBuilder.CreateIndex(
                name: "IX_IncidentesCarretera_Ubicacion_Spatial",
                table: "IncidentesCarretera",
                column: "Ubicacion")
                .Annotation("Npgsql:IndexMethod", "gist");

            migrationBuilder.CreateIndex(
                name: "IX_IncidentesCarretera_Zona",
                table: "IncidentesCarretera",
                column: "Zona");

            migrationBuilder.CreateIndex(
                name: "IX_ItinerarioItems_AtractivoId",
                table: "ItinerarioItems",
                column: "AtractivoId");

            migrationBuilder.CreateIndex(
                name: "IX_ItinerarioItems_ItinerarioId",
                table: "ItinerarioItems",
                column: "ItinerarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Itinerarios_Slug",
                table: "Itinerarios",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Noticias_CreatedAt",
                table: "Noticias",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Noticias_Estado",
                table: "Noticias",
                column: "Estado");

            migrationBuilder.CreateIndex(
                name: "IX_Noticias_Slug",
                table: "Noticias",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Noticias_Titulo",
                table: "Noticias",
                column: "Titulo");

            migrationBuilder.CreateIndex(
                name: "IX_PlanViajeItems_PlanViajeId_AtractivoId",
                table: "PlanViajeItems",
                columns: new[] { "PlanViajeId", "AtractivoId" });

            migrationBuilder.CreateIndex(
                name: "IX_PlanViajes_DeviceToken",
                table: "PlanViajes",
                column: "DeviceToken",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_PuntosReferenciaAbc_AbcId",
                table: "PuntosReferenciaAbc",
                column: "AbcId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PuntosReferenciaAbc_Nombre",
                table: "PuntosReferenciaAbc",
                column: "Nombre");

            migrationBuilder.CreateIndex(
                name: "IX_PuntosReferenciaAbc_Ruta",
                table: "PuntosReferenciaAbc",
                column: "Ruta");

            migrationBuilder.CreateIndex(
                name: "IX_PuntosReferenciaAbc_Tipo",
                table: "PuntosReferenciaAbc",
                column: "Tipo");

            migrationBuilder.CreateIndex(
                name: "IX_PuntosReferenciaAbc_Ubicacion_Spatial",
                table: "PuntosReferenciaAbc",
                column: "Ubicacion")
                .Annotation("Npgsql:IndexMethod", "gist");

            migrationBuilder.CreateIndex(
                name: "IX_PuntosReferenciaAbc_Vigente",
                table: "PuntosReferenciaAbc",
                column: "Vigente");

            migrationBuilder.CreateIndex(
                name: "IX_Resenas_AtractivoId",
                table: "Resenas",
                column: "AtractivoId");

            migrationBuilder.CreateIndex(
                name: "IX_Resenas_EsAprobada",
                table: "Resenas",
                column: "EsAprobada");

            migrationBuilder.CreateIndex(
                name: "IX_Resenas_FechaResena",
                table: "Resenas",
                column: "FechaResena");

            migrationBuilder.CreateIndex(
                name: "IX_Resenas_Puntuacion",
                table: "Resenas",
                column: "Puntuacion");

            migrationBuilder.CreateIndex(
                name: "IX_ServicioImagenes_ServicioId",
                table: "ServicioImagenes",
                column: "ServicioId");

            migrationBuilder.CreateIndex(
                name: "IX_Servicios_CategoriaId",
                table: "Servicios",
                column: "CategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_Servicios_EsActivo",
                table: "Servicios",
                column: "EsActivo");

            migrationBuilder.CreateIndex(
                name: "IX_Servicios_EsActivo_EsDestacado",
                table: "Servicios",
                columns: new[] { "EsActivo", "EsDestacado" });

            migrationBuilder.CreateIndex(
                name: "IX_Servicios_Nombre",
                table: "Servicios",
                column: "Nombre");

            migrationBuilder.CreateIndex(
                name: "IX_Servicios_Slug",
                table: "Servicios",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Servicios_Subcategoria",
                table: "Servicios",
                column: "Subcategoria");

            migrationBuilder.CreateIndex(
                name: "IX_Servicios_UbicacionId",
                table: "Servicios",
                column: "UbicacionId");

            migrationBuilder.CreateIndex(
                name: "IX_Ubicaciones_Latitud",
                table: "Ubicaciones",
                column: "Latitud");

            migrationBuilder.CreateIndex(
                name: "IX_Ubicaciones_Longitud",
                table: "Ubicaciones",
                column: "Longitud");

            migrationBuilder.CreateIndex(
                name: "IX_Ubicaciones_Nombre",
                table: "Ubicaciones",
                column: "Nombre");

            migrationBuilder.CreateIndex(
                name: "IX_Ubicaciones_Slug",
                table: "Ubicaciones",
                column: "Slug");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_Email",
                table: "Usuarios",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AlertasLocales");

            migrationBuilder.DropTable(
                name: "AtractivoEtiquetas");

            migrationBuilder.DropTable(
                name: "AtractivoImagenes");

            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "BusquedasFallidas");

            migrationBuilder.DropTable(
                name: "Contactos");

            migrationBuilder.DropTable(
                name: "DatosUtiles");

            migrationBuilder.DropTable(
                name: "EstadoCarretera");

            migrationBuilder.DropTable(
                name: "IncidentesCarretera");

            migrationBuilder.DropTable(
                name: "ItinerarioItems");

            migrationBuilder.DropTable(
                name: "MetricasVisita");

            migrationBuilder.DropTable(
                name: "Noticias");

            migrationBuilder.DropTable(
                name: "PlanViajeItems");

            migrationBuilder.DropTable(
                name: "PortalConfig");

            migrationBuilder.DropTable(
                name: "PuntosReferenciaAbc");

            migrationBuilder.DropTable(
                name: "PushNotificationLogs");

            migrationBuilder.DropTable(
                name: "PushSubscriptions");

            migrationBuilder.DropTable(
                name: "Resenas");

            migrationBuilder.DropTable(
                name: "RutaTramos");

            migrationBuilder.DropTable(
                name: "ServicioImagenes");

            migrationBuilder.DropTable(
                name: "Traducciones");

            migrationBuilder.DropTable(
                name: "Usuarios");

            migrationBuilder.DropTable(
                name: "Etiquetas");

            migrationBuilder.DropTable(
                name: "Itinerarios");

            migrationBuilder.DropTable(
                name: "PlanViajes");

            migrationBuilder.DropTable(
                name: "Atractivos");

            migrationBuilder.DropTable(
                name: "Servicios");

            migrationBuilder.DropTable(
                name: "Categorias");

            migrationBuilder.DropTable(
                name: "Ubicaciones");
        }
    }
}
