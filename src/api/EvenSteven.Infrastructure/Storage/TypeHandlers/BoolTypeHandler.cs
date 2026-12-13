using System.Data;
using Dapper;

namespace EvenSteven.Infrastructure.Storage.TypeHandlers
{
    internal class BoolTypeHandler : SqlMapper.TypeHandler<bool>
    {
        public override void SetValue(IDbDataParameter parameter, bool value)
        {
            parameter.Value = value ? 1 : 0;
        }

        public override bool Parse(object value)
        {
            if (value is null || value is DBNull)
            {
                return false;
            }

            return value switch
            {
                bool b => b,
                long l => l != 0,
                int i => i != 0,
                _ => value.ToString() is "1" or "true" or "True" or "TRUE"
            };
        }
    }
}
