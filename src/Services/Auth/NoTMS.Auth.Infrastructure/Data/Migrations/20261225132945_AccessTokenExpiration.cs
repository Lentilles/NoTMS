using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NoTMS.Auth.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261225132945_AccessTokenExpiration : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "AccessExpiresAt",
            table: "RefreshSessions",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_RefreshSessions_AccessTokenHash",
            table: "RefreshSessions",
            column: "AccessTokenHash",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_RefreshSessions_AccessTokenHash",
            table: "RefreshSessions");

        migrationBuilder.DropColumn(
            name: "AccessExpiresAt",
            table: "RefreshSessions");
    }
}
