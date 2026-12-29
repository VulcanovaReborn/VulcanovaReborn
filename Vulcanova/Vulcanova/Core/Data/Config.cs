using System.IO;
using LiteDB;
using LiteDB.Async;
using Microsoft.Maui.Storage;
using Prism.Ioc;

namespace Vulcanova.Core.Data;

public static class Config
{
    public static void RegisterLiteDb(this IContainerRegistry containerRegistry)
    {
        var dbPath = Path.Combine(FileSystem.AppDataDirectory, "data.db");
        EntityMappings.BuildAll(BsonMapper.Global);

        var db = new LiteDatabaseAsync(dbPath);

        LiteDbMigrator.Migrate(db.UnderlyingDatabase);

        containerRegistry.RegisterInstance(typeof(LiteDatabaseAsync), db);
    }
}
