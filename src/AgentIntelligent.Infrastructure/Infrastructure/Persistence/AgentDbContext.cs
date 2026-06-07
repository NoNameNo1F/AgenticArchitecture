using AgentIntelligent.Domain.Aggregates;
using AgentIntelligent.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgentIntelligent.Infrastructure.Persistence;

/// <summary>
/// EF Core DbContext for the AgentIntelligent system.
/// Tables: query_sessions, conversation_turns (owned), llm_providers,
///         chat_sessions, session_turns, activity_event_records.
/// </summary>
public sealed class AgentDbContext(DbContextOptions<AgentDbContext> options) : DbContext(options)
{
    public DbSet<QuerySession>         QuerySessions         => Set<QuerySession>();
    public DbSet<LlmProvider>          LlmProviders          => Set<LlmProvider>();
    public DbSet<ChatSession>          ChatSessions          => Set<ChatSession>();
    public DbSet<SessionTurn>          SessionTurns          => Set<SessionTurn>();
    public DbSet<ActivityEventRecord>  ActivityEventRecords  => Set<ActivityEventRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new QuerySessionConfiguration());
        modelBuilder.ApplyConfiguration(new LlmProviderConfiguration());
        modelBuilder.ApplyConfiguration(new ChatSessionConfiguration());
        modelBuilder.ApplyConfiguration(new SessionTurnConfiguration());
        modelBuilder.ApplyConfiguration(new ActivityEventRecordConfiguration());
    }
}

// ── Query Session ──────────────────────────────────────────────────────────

file sealed class QuerySessionConfiguration : IEntityTypeConfiguration<QuerySession>
{
    public void Configure(EntityTypeBuilder<QuerySession> builder)
    {
        builder.ToTable("query_sessions");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id");

        // QueryText value object — flatten to single column
        builder.OwnsOne(e => e.Query, qb =>
        {
            qb.Property(q => q.Value)
              .HasColumnName("query_text")
              .HasMaxLength(QueryText.MaxLength)
              .IsRequired();
        });

        builder.Property(e => e.SelectedPattern)
               .HasColumnName("selected_pattern")
               .HasMaxLength(100);

        builder.Property(e => e.SelectionReason)
               .HasColumnName("selection_reason");

        builder.Property(e => e.FinalAnswer)
               .HasColumnName("final_answer");

        builder.Property(e => e.ErrorMessage)
               .HasColumnName("error_message");

        builder.Property(e => e.Status)
               .HasColumnName("status")
               .HasConversion<string>()
               .HasMaxLength(20)
               .IsRequired();

        builder.Property(e => e.CreatedAt)
               .HasColumnName("created_at")
               .IsRequired();

        builder.Property(e => e.CompletedAt)
               .HasColumnName("completed_at");

        // Map the private backing field _turns
        builder.Navigation(e => e.Turns).HasField("_turns");

        builder.OwnsMany(e => e.Turns, tb =>
        {
            tb.ToTable("conversation_turns");
            tb.WithOwner().HasForeignKey("session_id");

            // Shadow PK — ConversationTurn has no Id property
            tb.Property<int>("id").HasColumnName("id").ValueGeneratedOnAdd();
            tb.HasKey("id");

            tb.Property(t => t.Role)
              .HasColumnName("role")
              .HasMaxLength(20)
              .IsRequired();

            tb.Property(t => t.Content)
              .HasColumnName("content")
              .IsRequired();

            tb.Property(t => t.Timestamp)
              .HasColumnName("timestamp")
              .IsRequired();

            tb.ToTable(tb2 => tb2.HasCheckConstraint("chk_role", "role IN ('user', 'assistant')"));
        });
    }
}

// ── LLM Provider ───────────────────────────────────────────────────────────

file sealed class LlmProviderConfiguration : IEntityTypeConfiguration<LlmProvider>
{
    public void Configure(EntityTypeBuilder<LlmProvider> builder)
    {
        builder.ToTable("llm_providers");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id");

        builder.Property(e => e.Name)
               .HasColumnName("name")
               .HasMaxLength(200)
               .IsRequired();

        builder.Property(e => e.ProviderType)
               .HasColumnName("provider_type")
               .HasConversion<string>()
               .HasMaxLength(30)
               .IsRequired();

        builder.Property(e => e.ModelId)
               .HasColumnName("model_id")
               .HasMaxLength(200)
               .IsRequired();

        builder.Property(e => e.BaseUrl)
               .HasColumnName("base_url")
               .HasMaxLength(500);

        builder.Property(e => e.IsActive)
               .HasColumnName("is_active")
               .IsRequired();

        builder.Property(e => e.IsDefault)
               .HasColumnName("is_default")
               .IsRequired();

        builder.Property(e => e.CreatedAt)
               .HasColumnName("created_at")
               .IsRequired();

        builder.Property(e => e.UpdatedAt)
               .HasColumnName("updated_at")
               .IsRequired();

        // ApiKey value object — nullable, flatten to single column
        builder.OwnsOne(e => e.ApiKey, akb =>
        {
            akb.Property(a => a.Value)
               .HasColumnName("api_key")
               .HasMaxLength(500);
        });

        builder.HasIndex(e => e.IsDefault)
               .HasDatabaseName("ix_llm_providers_is_default");
    }
}

// ── Chat Session ───────────────────────────────────────────────────────────

file sealed class ChatSessionConfiguration : IEntityTypeConfiguration<ChatSession>
{
    public void Configure(EntityTypeBuilder<ChatSession> builder)
    {
        builder.ToTable("chat_sessions");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id");

        builder.Property(e => e.UserId)
               .HasColumnName("user_id")
               .HasMaxLength(200)
               .IsRequired();

        builder.Property(e => e.EnabledTools)
               .HasColumnName("enabled_tools")
               .HasColumnType("text[]")
               .IsRequired();

        builder.Property(e => e.ProviderId)
               .HasColumnName("provider_id");

        builder.Property(e => e.ModelName)
               .HasColumnName("model_name")
               .HasMaxLength(100);

        builder.Property(e => e.Effort)
               .HasColumnName("effort")
               .HasConversion<string>()
               .HasMaxLength(10)
               .IsRequired();

        builder.Property(e => e.CreatedAt)
               .HasColumnName("created_at")
               .IsRequired();

        builder.Property(e => e.ClosedAt)
               .HasColumnName("closed_at");
    }
}

// ── Session Turn ──────────────────────────────────────────────────────────

file sealed class SessionTurnConfiguration : IEntityTypeConfiguration<SessionTurn>
{
    public void Configure(EntityTypeBuilder<SessionTurn> builder)
    {
        builder.ToTable("session_turns");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id");

        builder.Property(e => e.SessionId)
               .HasColumnName("session_id")
               .IsRequired();

        builder.Property(e => e.Role)
               .HasColumnName("role")
               .HasMaxLength(20)
               .IsRequired();

        builder.Property(e => e.Content)
               .HasColumnName("content")
               .IsRequired();

        builder.Property(e => e.ChosenPattern)
               .HasColumnName("chosen_pattern")
               .HasMaxLength(30);

        builder.Property(e => e.AttachmentPaths)
               .HasColumnName("attachment_paths")
               .HasColumnType("text[]")
               .IsRequired();

        builder.Property(e => e.CreatedAt)
               .HasColumnName("created_at")
               .IsRequired();

        builder.ToTable(tb => tb.HasCheckConstraint("chk_session_turn_role", "role IN ('user', 'assistant')"));
    }
}

// ── Activity Event Record ─────────────────────────────────────────────────

file sealed class ActivityEventRecordConfiguration : IEntityTypeConfiguration<ActivityEventRecord>
{
    public void Configure(EntityTypeBuilder<ActivityEventRecord> builder)
    {
        builder.ToTable("activity_event_records");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id");

        builder.Property(e => e.SessionId)
               .HasColumnName("session_id")
               .IsRequired();

        builder.Property(e => e.TurnId)
               .HasColumnName("turn_id");

        builder.Property(e => e.EventType)
               .HasColumnName("event_type")
               .HasMaxLength(40)
               .IsRequired();

        builder.Property(e => e.StepIndex)
               .HasColumnName("step_index")
               .IsRequired();

        builder.Property(e => e.Label)
               .HasColumnName("label")
               .IsRequired();

        builder.Property(e => e.Detail)
               .HasColumnName("detail");

        builder.Property(e => e.OccurredAt)
               .HasColumnName("occurred_at")
               .IsRequired();

        builder.HasIndex(e => new { e.SessionId, e.OccurredAt })
               .HasDatabaseName("idx_activity_session");
    }
}
