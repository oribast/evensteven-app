using System.Data;
using Dapper;
using EvenSteven.Shared.Models;

namespace EvenSteven.Infrastructure.Storage.TypeHandlers
{
    internal class ParticipantRoleTypeHandler : SqlMapper.TypeHandler<ParticipantRole>
    {
        public override void SetValue(IDbDataParameter parameter, ParticipantRole value)
        {
            parameter.Value = (short)value;
        }

        public override ParticipantRole Parse(object value)
        {
            return (ParticipantRole)Convert.ToInt16(value);
        }
    }
}
