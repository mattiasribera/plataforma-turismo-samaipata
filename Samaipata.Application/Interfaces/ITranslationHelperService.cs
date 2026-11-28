namespace Samaipata.Application.Interfaces;

public interface ITranslationHelperService
{
    Task ApplyTranslationsAsync<T>(T dto, Guid entityId, string entityTable, string language) where T : class;
    Task<Dictionary<Guid, Dictionary<string, string>>> GetTranslationsBatchAsync(IEnumerable<Guid> entityIds, string entityTable, string language);
    void ApplyTranslationObject<T>(T dto, Dictionary<string, string> translations) where T : class;
    Task SeedDemoTranslationsAsync();
}
