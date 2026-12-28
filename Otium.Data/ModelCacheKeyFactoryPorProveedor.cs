using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Otium.Data;

/// <summary>
/// Evita que EF Core reutilice el modelo compilado de un proveedor para otro
/// cuando el mismo <see cref="ApplicationDbContext"/> se usa con SQLite y PostgreSQL
/// en el mismo proceso (pruebas de integración y herramientas de diseño).
/// </summary>
internal sealed class ModelCacheKeyFactoryPorProveedor : IModelCacheKeyFactory
{
    public object Create(DbContext context, bool designTime)
    {
        var proveedor = context.Database.ProviderName;
        return (context.GetType(), proveedor, designTime);
    }
}
