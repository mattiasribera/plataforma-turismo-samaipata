using Samaipata.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Samaipata.Core.Entities;
using Samaipata.Infrastructure;

namespace Samaipata.Infrastructure.Translation;


public class TranslationHelperService : ITranslationHelperService
{
    private readonly ApplicationDbContext _context;

    public TranslationHelperService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task ApplyTranslationsAsync<T>(T dto, Guid entityId, string entityTable, string language) where T : class
    {
        if (language == "es") return;

        var traducciones = await _context.Traducciones
            .Where(t => t.TablaRelacionada == entityTable && t.RegistroId == entityId && t.Idioma == language)
            .ToListAsync();

        if (!traducciones.Any()) return;

        ApplyTranslationObject(dto, traducciones.ToDictionary(t => t.Campo, t => t.Valor ?? ""));
    }

    public async Task<Dictionary<Guid, Dictionary<string, string>>> GetTranslationsBatchAsync(IEnumerable<Guid> entityIds, string entityTable, string language)
    {
        if (language == "es") return new Dictionary<Guid, Dictionary<string, string>>();

        var idList = entityIds.ToList();
        if (!idList.Any()) return new Dictionary<Guid, Dictionary<string, string>>();

        var traducciones = await _context.Traducciones
            .Where(t => t.TablaRelacionada == entityTable && idList.Contains(t.RegistroId) && t.Idioma == language)
            .ToListAsync();

        return traducciones
            .GroupBy(t => t.RegistroId)
            .ToDictionary(g => g.Key, g => g.ToDictionary(t => t.Campo, t => t.Valor ?? ""));
    }

    public void ApplyTranslationObject<T>(T dto, Dictionary<string, string> translations) where T : class
    {
        if (translations.Count == 0) return;

        var propertyMap = new Dictionary<string, string>
        {
            { "Nombre", "Nombre" },
            { "Descripcion", "Descripcion" },
            { "DescripcionLarga", "DescripcionLarga" }
        };

        foreach (var kvp in translations)
        {
            if (propertyMap.TryGetValue(kvp.Key, out var propertyName))
            {
                try
                {
                    var property = typeof(T).GetProperty(propertyName);
                    property?.SetValue(dto, kvp.Value);
                }
                catch
                {
                    // Silently fail - keep original value if translation fails
                }
            }
        }
    }

    public async Task SeedDemoTranslationsAsync()
    {
        var atractivos = await _context.Atractivos.Take(3).ToListAsync();
        var existingTranslations = await _context.Traducciones.AnyAsync();
        
        if (existingTranslations) return;

        var traducciones = new List<Traduccion>();
        
        foreach (var atractivo in atractivos)
        {
            traducciones.Add(new Traduccion
            {
                TablaRelacionada = "Atractivos",
                RegistroId = atractivo.Id,
                Campo = "Nombre",
                Idioma = "en",
                Valor = $"The ancient fortress of {atractivo.Nombre}",
                CreatedAt = DateTime.UtcNow
            });
            
            traducciones.Add(new Traduccion
            {
                TablaRelacionada = "Atractivos",
                RegistroId = atractivo.Id,
                Campo = "Nombre",
                Idioma = "pt",
                Valor = $"A antiga fortaleza de {atractivo.Nombre}",
                CreatedAt = DateTime.UtcNow
            });
        }

        await _context.Traducciones.AddRangeAsync(traducciones);
        await _context.SaveChangesAsync();
    }
}