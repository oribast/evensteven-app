using FluentMigrator;

namespace EvenSteven.Infrastructure.Storage.Migrations;

[Migration(3)]
public sealed class UniqueOwnerInRoomIndex : Migration
{
    public override void Up()
    {
        Execute.Sql("""
            CREATE UNIQUE INDEX IX_Participants_RoomId_Owner
                ON Participants (RoomId)
                WHERE Role = 2;
            """);
    }

    public override void Down()
    {
        Delete.Index("IX_Participants_RoomId_Owner")
            .OnTable("Participants");
    }
}
