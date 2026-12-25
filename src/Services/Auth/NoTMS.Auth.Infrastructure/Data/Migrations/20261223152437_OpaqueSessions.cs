using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NoTMS.Auth.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261223152437_OpaqueSessions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "AccessTokenHash",
            table: "RefreshSessions",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SecurityStamp",
            table: "RefreshSessions",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "SessionId",
            table: "RefreshSessions",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_RefreshSessions_SessionId",
            table: "RefreshSessions",
            column: "SessionId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_RefreshSessions_SessionId",
            table: "RefreshSessions");

        migrationBuilder.DropColumn(
            name: "AccessTokenHash",
            table: "RefreshSessions");

        migrationBuilder.DropColumn(
            name: "SecurityStamp",
            table: "RefreshSessions");

        migrationBuilder.DropColumn(
            name: "SessionId",
            table: "RefreshSessions");
    }
}
