using System.Reflection;
using System.Threading.Tasks;
using AutoMapper;
using Prism.Ioc;

namespace Vulcanova.Core.Mapping;

public static class Config
{
    public static void RegisterAutoMapper(this IContainerRegistry containerRegistry)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var mapper = Task.Run(() => new Mapper(new MapperConfiguration(cfg => cfg.AddMaps(assembly))));

        containerRegistry.RegisterSingleton<IMapper>(() => mapper.GetAwaiter().GetResult());
    }
}