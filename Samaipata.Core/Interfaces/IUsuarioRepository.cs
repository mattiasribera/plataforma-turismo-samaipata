using Samaipata.Core.Entities;

namespace Samaipata.Core.Interfaces;

public interface IUsuarioRepository : IRepository<Usuario>
{
    Task<Usuario?> GetByEmailAsync(string email);
    Task<Usuario?> GetByEmailWithIncludesAsync(string email);
    Task<IEnumerable<Usuario>> GetAllWithIncludesAsync();
    Task<bool> ExistsByEmailAsync(string email);
}
