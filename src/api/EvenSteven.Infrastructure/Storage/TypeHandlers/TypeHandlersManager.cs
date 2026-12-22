using Dapper;
using Microsoft.Extensions.DependencyInjection;

namespace EvenSteven.Infrastructure.Storage.TypeHandlers
{
    public static class TypeHandlersManager
    {
        public static IServiceCollection RegisterSqliteTypeHandlers(this IServiceCollection services)
        {
            SqlMapper.AddTypeHandler(new GuidTypeHandler());
            SqlMapper.AddTypeHandler(new DateTimeOffsetTypeHandler());
            SqlMapper.AddTypeHandler(new BoolTypeHandler());
            SqlMapper.AddTypeHandler(new ParticipantRoleTypeHandler());

            return services;
        }
    }
}
