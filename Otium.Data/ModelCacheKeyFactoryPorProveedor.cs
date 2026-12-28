using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Otium.Data;

/// <summary>
/// Evita que EF Core reutilice el modelo compilado de un proveedor para otro
/// cuando el mismo <see cref="ApplicationDbContext"/> se usa con SQLite y PostgreSQL
/// en el mismo proceso (pruebas de integración y herramientas de diseño). También
/// incluye la versión del esquema de Identity, que modifica el modelo.
/// </summary>
internal sealed class ModelCacheKeyFactoryPorProveedor : IModelCacheKeyFactory
{
    public object Create(DbContext context, bool designTime)
    {
        var proveedor = context.Database.ProviderName;
        var esquemaIdentity = context.GetService<IDbContextOptions>()
            .Extensions.OfType<CoreOptionsExtension>()
            .FirstOrDefault()?.ApplicationServiceProvider
            ?.GetService<IOptions<IdentityOptions>>()
            ?.Value.Stores.SchemaVersion;

        return (context.GetType(), proveedor, esquemaIdentity, designTime);
    }
}
