using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NoTMS.Auth.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261225133425_RefreshTokenHistory : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE "RefreshSessions" SET "SessionId" = gen_random_uuid() WHERE "SessionId" IS NULL
            """);

        migrationBuilder.DropPrimaryKey(
            name: "PK_RefreshSessions",
            table: "RefreshSessions");

        migrationBuilder.DropIndex(
            name: "IX_RefreshSessions_SessionId",
            table: "RefreshSessions");

        migrationBuilder.AlterColumn<Guid>(
            name: "SessionId",
            table: "RefreshSessions",
            type: "uuid",
            nullable: false,
            oldClrType: typeof(Guid),
            oldType: "uuid",
            oldNullable: true);

        migrationBuilder.AddPrimaryKey(
            name: "PK_RefreshSessions",
            table: "RefreshSessions",
            column: "SessionId");

        migrationBuilder.CreateTable(
            name: "UsedRefreshTokens",
            columns: table => new
            {
                TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                SessionId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UsedRefreshTokens", x => x.TokenHash);
                table.ForeignKey(
                    name: "FK_UsedRefreshTokens_RefreshSessions_SessionId",
                    column: x => x.SessionId,
                    principalTable: "RefreshSessions",
                    principalColumn: "SessionId",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_RefreshSessions_TokenHash",
            table: "RefreshSessions",
            column: "TokenHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_UsedRefreshTokens_SessionId",
            table: "UsedRefreshTokens",
            column: "SessionId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "UsedRefreshTokens");

        migrationBuilder.DropPrimaryKey(
            name: "PK_RefreshSessions",
            table: "RefreshSessions");

        migrationBuilder.DropIndex(
            name: "IX_RefreshSessions_TokenHash",
            table: "RefreshSessions");

        migrationBuilder.AlterColumn<Guid>(
            name: "SessionId",
            table: "RefreshSessions",
            type: "uuid",
            nullable: true,
            oldClrType: typeof(Guid),
            oldType: "uuid");

        migrationBuilder.AddPrimaryKey(
            name: "PK_RefreshSessions",
            table: "RefreshSessions",
            column: "TokenHash");

        migrationBuilder.CreateIndex(
            name: "IX_RefreshSessions_SessionId",
            table: "RefreshSessions",
            column: "SessionId",
            unique: true);
    }
}
