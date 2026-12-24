using System;
using System.Collections.Generic;
using System.Text;
using FluentMigrator;

namespace EvenSteven.Infrastructure.Storage.Migrations
{
    [Migration(2)]
    public class UniqueParticipantPairCodeIndex : Migration
    {
        public override void Up()
        {
            Create.Index("IX_Participant_RoomId_PairCode")
                .OnTable("Participants")
                .OnColumn("RoomId").Ascending()
                .OnColumn("PairCode").Ascending()
                .WithOptions().Unique();
        }

        public override void Down()
        {
            Delete.Index("IX_Participant_RoomId_PairCode");
        }
    }
}
