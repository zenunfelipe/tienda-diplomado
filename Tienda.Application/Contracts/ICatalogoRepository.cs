using Tienda.Application.Models;

namespace Tienda.Application.Contracts;

public interface ICatalogoRepository
{
    Task<IReadOnlyList<CatalogoResponseDto>> ObtenerCatalogoAsync(CancellationToken ct = default);
    Task InvalidarCacheAsync();
}