using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppointMe.Organizations.Database.Migrations;

/// <inheritdoc />
public partial class _20261219203352_AddInvitationLastSentAt : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "LastSentAt",
            schema: "organizations",
            table: "EmployeeInvitations",
            type: "datetimeoffset",
            nullable: false,
            defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

        // Existing invitations were last sent when they were created (or resent, which wasn't recorded).
        migrationBuilder.Sql("UPDATE [organizations].[EmployeeInvitations] SET [LastSentAt] = [InvitedAt];");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "LastSentAt",
            schema: "organizations",
            table: "EmployeeInvitations");
    }
}
