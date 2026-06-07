using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgentIntelligent.Infrastructure.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddChatSessionTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ── chat_sessions ─────────────────────────────────────────────────
            migrationBuilder.CreateTable(
                name: "chat_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    enabled_tools = table.Column<string[]>(type: "text[]", nullable: false, defaultValue: Array.Empty<string>()),
                    provider_id = table.Column<Guid>(type: "uuid", nullable: true),
                    model_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    effort = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, defaultValue: "Balanced"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    closed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_chat_sessions", x => x.id);
                    table.CheckConstraint("chk_chat_session_effort", "effort IN ('Low', 'Balanced', 'High')");
                });

            migrationBuilder.CreateIndex(
                name: "ix_chat_sessions_user_id",
                table: "chat_sessions",
                column: "user_id");

            // ── session_turns ─────────────────────────────────────────────────
            migrationBuilder.CreateTable(
                name: "session_turns",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    content = table.Column<string>(type: "text", nullable: false),
                    chosen_pattern = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    attachment_paths = table.Column<string[]>(type: "text[]", nullable: false, defaultValue: Array.Empty<string>()),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_session_turns", x => x.id);
                    table.CheckConstraint("chk_session_turn_role", "role IN ('user', 'assistant')");
                    table.ForeignKey(
                        name: "FK_session_turns_chat_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "chat_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_session_turns_session_id",
                table: "session_turns",
                column: "session_id");

            // ── activity_event_records ────────────────────────────────────────
            migrationBuilder.CreateTable(
                name: "activity_event_records",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    turn_id = table.Column<Guid>(type: "uuid", nullable: true),
                    event_type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    step_index = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    label = table.Column<string>(type: "text", nullable: false),
                    detail = table.Column<string>(type: "text", nullable: true),
                    occurred_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_activity_event_records", x => x.id);
                    table.ForeignKey(
                        name: "FK_activity_event_records_chat_sessions_session_id",
                        column: x => x.session_id,
                        principalTable: "chat_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_activity_event_records_session_turns_turn_id",
                        column: x => x.turn_id,
                        principalTable: "session_turns",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "idx_activity_session",
                table: "activity_event_records",
                columns: ["session_id", "occurred_at"]);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "activity_event_records");
            migrationBuilder.DropTable(name: "session_turns");
            migrationBuilder.DropTable(name: "chat_sessions");
        }
    }
}
