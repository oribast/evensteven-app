using System.Data;
using System.Globalization;

using Dapper;

using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.TypeHandlers;

internal sealed class ParticipantRoleTypeHandler : SqlMapper.TypeHandler<ParticipantRole>
{
    public override void SetValue(IDbDataParameter parameter, ParticipantRole value)
    {
        parameter.Value = (short)value;
    }

    public override ParticipantRole Parse(object value)
    {
        return (ParticipantRole)Convert.ToInt16(value, CultureInfo.InvariantCulture);
    }
}
