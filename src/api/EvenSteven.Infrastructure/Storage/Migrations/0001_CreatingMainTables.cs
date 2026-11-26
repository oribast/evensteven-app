using System.Data;
using FluentMigrator;

namespace EvenSteven.Infrastructure.Storage.Migrations
{
    [Migration(1)]
    public class CreatingMainTables : Migration
    {
        public override void Up()
        {
            Create.Table("Rooms")
                .WithColumn("Id").AsGuid().PrimaryKey()
                .WithColumn("Title").AsString(200).NotNullable()
                .WithColumn("InviteCode").AsString(16).NotNullable().Unique()
                .WithColumn("PasswordHash").AsString(512).Nullable()
                .WithColumn("Version").AsInt64().NotNullable().WithDefaultValue(1)
                .WithColumn("CreatedAt").AsDateTime().NotNullable().WithDefaultValue(SystemMethods.CurrentUTCDateTime)
                .WithColumn("UpdatedAt").AsDateTime().NotNullable().WithDefaultValue(SystemMethods.CurrentUTCDateTime);

            Create.Table("Participants")
                .WithColumn("Id").AsGuid().PrimaryKey()
                .WithColumn("RoomId").AsGuid().NotNullable().Indexed()
                    .ForeignKey("FK_Participants_Rooms_RoomId", "Rooms", "Id").OnDelete(Rule.Cascade)
                .WithColumn("Name").AsString(100).NotNullable()
                .WithColumn("Role").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("PairCode").AsString(6).Nullable()
                .WithColumn("PairCodeExpiresAt").AsDateTime().Nullable()
                .WithColumn("IsDeleted").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("CreatedAt").AsDateTime().NotNullable().WithDefaultValue(SystemMethods.CurrentUTCDateTime);

            Create.Table("ParticipantDevices")
                .WithColumn("ParticipantId").AsGuid().NotNullable().PrimaryKey("PK_ParticipantDevices")
                    .ForeignKey("FK_ParticipantDevices_Participants_ParticipantId", "Participants", "Id").OnDelete(Rule.Cascade)
                .WithColumn("DeviceTokenHash").AsString(64).NotNullable().PrimaryKey("PK_ParticipantDevices").Indexed()
                .WithColumn("RoomId").AsGuid().NotNullable()
                    .ForeignKey("FK_ParticipantDevices_Rooms_RoomId", "Rooms", "Id").OnDelete(Rule.None)
                .WithColumn("CreatedAt").AsDateTime().NotNullable().WithDefaultValue(SystemMethods.CurrentUTCDateTime);

            Create.Index("IX_ParticipantDevices_RoomId_DeviceTokenHash")
                .OnTable("ParticipantDevices")
                .OnColumn("RoomId").Ascending()
                .OnColumn("DeviceTokenHash").Ascending()
                .WithOptions().Unique();

            Create.Table("Expenses")
                .WithColumn("Id").AsGuid().PrimaryKey()
                .WithColumn("RoomId").AsGuid().NotNullable().Indexed()
                    .ForeignKey("FK_Expenses_Rooms_RoomId", "Rooms", "Id").OnDelete(Rule.Cascade)
                .WithColumn("PayerId").AsGuid().NotNullable().Indexed()
                    .ForeignKey("FK_Expenses_Participants_PayerId", "Participants", "Id").OnDelete(Rule.None)
                .WithColumn("CreatedById").AsGuid().NotNullable().Indexed()
                    .ForeignKey("FK_Expenses_Participants_CreatedById", "Participants", "Id").OnDelete(Rule.None)
                .WithColumn("Amount").AsInt64().NotNullable()
                .WithColumn("Note").AsString(500).Nullable()
                .WithColumn("IsReverted").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("RevertedById").AsGuid().Nullable().Indexed()
                    .ForeignKey("FK_Expenses_Participants_RevertedById", "Participants", "Id").OnDelete(Rule.None)
                .WithColumn("RevertedAt").AsDateTime().Nullable().WithDefaultValue(null)
                .WithColumn("CreatedAt").AsDateTime().NotNullable().WithDefaultValue(SystemMethods.CurrentUTCDateTime);

            Create.Table("ExpenseEntries")
                .WithColumn("Id").AsGuid().PrimaryKey()
                .WithColumn("ExpenseId").AsGuid().NotNullable().Indexed()
                    .ForeignKey("FK_ExpenseEntries_Expenses_ExpenseId", "Expenses", "Id").OnDelete(Rule.Cascade)
                .WithColumn("ParticipantId").AsGuid().NotNullable().Indexed()
                    .ForeignKey("FK_ExpenseEntries_Participants_ParticipantId", "Participants", "Id").OnDelete(Rule.None)
                .WithColumn("Share").AsInt64().NotNullable();

            Create.Index("IX_ExpenseEntries_ExpenseId_ParticipantId")
                .OnTable("ExpenseEntries")
                .OnColumn("ExpenseId").Ascending()
                .OnColumn("ParticipantId").Ascending()
                .WithOptions().Unique();
        }

        public override void Down()
        {
            Delete.Table("ExpenseEntries");
            Delete.Table("Expenses");
            Delete.Table("ParticipantDevices");
            Delete.Table("Participants");
            Delete.Table("Rooms");
        }
    }
}
