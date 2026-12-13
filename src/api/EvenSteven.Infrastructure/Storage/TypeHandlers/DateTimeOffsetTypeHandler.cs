using System.Data;
using System.Globalization;
using Dapper;

namespace EvenSteven.Infrastructure.Storage.TypeHandlers
{
    internal class DateTimeOffsetTypeHandler : SqlMapper.TypeHandler<DateTimeOffset>
    {
        public override void SetValue(IDbDataParameter parameter, DateTimeOffset value)
        {
            parameter.Value = value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);
        }

        public override DateTimeOffset Parse(object value)
        {
            return value is DateTimeOffset dto
                ? dto.ToUniversalTime()
                : DateTimeOffset.Parse(
                    (string)value,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
        }
    }
}
