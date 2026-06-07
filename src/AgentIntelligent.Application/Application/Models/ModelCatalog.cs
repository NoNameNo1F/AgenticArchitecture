namespace AgentIntelligent.Application.Models;

// ── Capability enum ────────────────────────────────────────────────────────

/// <summary>What kind of inference a model supports.</summary>
public enum ModelCapability
{
    Text,       // Chat / completion
    TTS,        // Text-to-speech
    Image,      // Image generation
    Video,      // Video generation
    Embedding,  // Vector embeddings
    Code        // Code generation (specialised)
}

// ── Model & catalogue DTOs ─────────────────────────────────────────────────

public sealed record ModelInfo
{
    public string Id { get; init; } = "";
    public string DisplayName { get; init; } = "";
    public ModelCapability[] Capabilities { get; init; } = [];
    public bool IsRecommended { get; init; }
    public string? Notes { get; init; }
}

public sealed record ProviderCatalog
{
    public string ProviderType { get; init; } = "";
    public string DisplayName { get; init; } = "";
    public string? DefaultBaseUrl { get; init; }
    public string DefaultModelId { get; init; } = "";
    public bool RequiresApiKey { get; init; }
    public IReadOnlyList<ModelInfo> Models { get; init; } = [];
}

// ── Static catalogue ───────────────────────────────────────────────────────

/// <summary>
/// In-process catalogue of known LLM models, grouped by provider.
/// Consumers may always specify a custom model ID not in this list.
/// Static fields are declared before <see cref="All"/> so C# initialises them first.
/// </summary>
public static class ModelCatalog
{
    // ── Anthropic ─────────────────────────────────────────────────────────

    public static readonly ProviderCatalog Anthropic = new()
    {
        ProviderType   = "Anthropic",
        DisplayName    = "Anthropic Claude",
        DefaultBaseUrl = "https://api.anthropic.com",
        DefaultModelId = "claude-sonnet-4-5-20251022",
        RequiresApiKey = true,
        Models =
        [
            // Claude 4.x
            new() { Id = "claude-opus-4-5-20251101",   DisplayName = "Claude Opus 4.5",         Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Most powerful — complex reasoning & analysis" },
            new() { Id = "claude-sonnet-4-5-20251022", DisplayName = "Claude Sonnet 4.5",       Capabilities = [ModelCapability.Text], IsRecommended = true,  Notes = "Best balance of intelligence and speed" },
            new() { Id = "claude-haiku-4-5-20251001",  DisplayName = "Claude Haiku 4.5",        Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Fastest and most compact Claude 4.x" },
            // Claude 3.x
            new() { Id = "claude-3-7-sonnet-20250219", DisplayName = "Claude 3.7 Sonnet",       Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Extended thinking / deep reasoning mode" },
            new() { Id = "claude-3-5-sonnet-20241022", DisplayName = "Claude 3.5 Sonnet",       Capabilities = [ModelCapability.Text], IsRecommended = false },
            new() { Id = "claude-3-5-haiku-20241022",  DisplayName = "Claude 3.5 Haiku",        Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Fast, lightweight" },
            new() { Id = "claude-3-opus-20240229",     DisplayName = "Claude 3 Opus",           Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Legacy flagship" },
            new() { Id = "claude-3-sonnet-20240229",   DisplayName = "Claude 3 Sonnet",         Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Legacy balanced" },
            new() { Id = "claude-3-haiku-20240307",    DisplayName = "Claude 3 Haiku",          Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Legacy fast" },
        ]
    };

    // ── OpenAI ────────────────────────────────────────────────────────────

    public static readonly ProviderCatalog OpenAI = new()
    {
        ProviderType   = "OpenAI",
        DisplayName    = "OpenAI",
        DefaultBaseUrl = "https://api.openai.com/v1",
        DefaultModelId = "gpt-4o",
        RequiresApiKey = true,
        Models =
        [
            // ── Text / Chat ────────────────────────────────────────────────
            new() { Id = "gpt-4o",          DisplayName = "GPT-4o",          Capabilities = [ModelCapability.Text], IsRecommended = true,  Notes = "Multimodal flagship — text + vision" },
            new() { Id = "gpt-4o-mini",     DisplayName = "GPT-4o mini",     Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Fast and cost-efficient" },
            new() { Id = "o4-mini",         DisplayName = "o4-mini",         Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Latest compact reasoning model" },
            new() { Id = "o3",              DisplayName = "o3",              Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Advanced multi-step reasoning" },
            new() { Id = "o3-mini",         DisplayName = "o3-mini",         Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Efficient reasoning" },
            new() { Id = "o1",              DisplayName = "o1",              Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Deep complex reasoning" },
            new() { Id = "o1-mini",         DisplayName = "o1-mini",         Capabilities = [ModelCapability.Text], IsRecommended = false },
            new() { Id = "gpt-4-turbo",     DisplayName = "GPT-4 Turbo",     Capabilities = [ModelCapability.Text], IsRecommended = false },
            new() { Id = "gpt-3.5-turbo",   DisplayName = "GPT-3.5 Turbo",   Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Lightweight, legacy" },
            // ── TTS ───────────────────────────────────────────────────────
            new() { Id = "tts-1",           DisplayName = "TTS-1",           Capabilities = [ModelCapability.TTS],  IsRecommended = false, Notes = "Standard real-time voice synthesis" },
            new() { Id = "tts-1-hd",        DisplayName = "TTS-1 HD",        Capabilities = [ModelCapability.TTS],  IsRecommended = true,  Notes = "High-definition voice synthesis" },
            new() { Id = "gpt-4o-mini-tts", DisplayName = "GPT-4o mini TTS", Capabilities = [ModelCapability.TTS],  IsRecommended = false, Notes = "Natural expressive TTS" },
            // ── Image ─────────────────────────────────────────────────────
            new() { Id = "gpt-image-1",     DisplayName = "GPT Image 1",     Capabilities = [ModelCapability.Image], IsRecommended = true,  Notes = "Latest OpenAI image generation" },
            new() { Id = "dall-e-3",        DisplayName = "DALL·E 3",        Capabilities = [ModelCapability.Image], IsRecommended = false, Notes = "High quality; supports revised prompts" },
            new() { Id = "dall-e-2",        DisplayName = "DALL·E 2",        Capabilities = [ModelCapability.Image], IsRecommended = false, Notes = "Legacy image generation" },
            // ── Embedding ─────────────────────────────────────────────────
            new() { Id = "text-embedding-3-large", DisplayName = "Embedding 3 Large", Capabilities = [ModelCapability.Embedding], IsRecommended = true,  Notes = "Highest embedding quality (3072 dims)" },
            new() { Id = "text-embedding-3-small", DisplayName = "Embedding 3 Small", Capabilities = [ModelCapability.Embedding], IsRecommended = false, Notes = "Efficient embeddings (1536 dims)" },
            new() { Id = "text-embedding-ada-002", DisplayName = "Ada 002",            Capabilities = [ModelCapability.Embedding], IsRecommended = false, Notes = "Legacy embedding model" },
        ]
    };

    // ── Google Gemini ─────────────────────────────────────────────────────

    public static readonly ProviderCatalog Gemini = new()
    {
        ProviderType   = "Gemini",
        DisplayName    = "Google Gemini",
        DefaultBaseUrl = "https://generativelanguage.googleapis.com",
        DefaultModelId = "gemini-2.0-flash",
        RequiresApiKey = true,
        Models =
        [
            // ── Text / Multimodal ──────────────────────────────────────────
            new() { Id = "gemini-2.5-pro-preview-05-06",   DisplayName = "Gemini 2.5 Pro Preview",   Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Most intelligent Gemini — deep thinking" },
            new() { Id = "gemini-2.5-flash-preview-04-17", DisplayName = "Gemini 2.5 Flash Preview", Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Best Gemini price-performance" },
            new() { Id = "gemini-2.0-flash",               DisplayName = "Gemini 2.0 Flash",         Capabilities = [ModelCapability.Text], IsRecommended = true,  Notes = "Next-gen speed and quality" },
            new() { Id = "gemini-2.0-flash-lite",          DisplayName = "Gemini 2.0 Flash Lite",    Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Ultra-fast, cost-efficient" },
            new() { Id = "gemini-1.5-pro",                 DisplayName = "Gemini 1.5 Pro",           Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Long context (2M tokens)" },
            new() { Id = "gemini-1.5-flash",               DisplayName = "Gemini 1.5 Flash",         Capabilities = [ModelCapability.Text], IsRecommended = false },
            new() { Id = "gemini-1.5-flash-8b",            DisplayName = "Gemini 1.5 Flash-8B",      Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Smallest Gemini 1.5" },
            new() { Id = "gemini-1.0-pro",                 DisplayName = "Gemini 1.0 Pro",           Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Legacy stable" },
            // ── Image ─────────────────────────────────────────────────────
            new() { Id = "imagen-3.0-generate-002",      DisplayName = "Imagen 3",        Capabilities = [ModelCapability.Image], IsRecommended = true,  Notes = "Highest quality image generation" },
            new() { Id = "imagen-3.0-fast-generate-001", DisplayName = "Imagen 3 Fast",   Capabilities = [ModelCapability.Image], IsRecommended = false, Notes = "Fast image generation" },
            new() { Id = "imagen-4.0-generate-preview",  DisplayName = "Imagen 4 Preview",Capabilities = [ModelCapability.Image], IsRecommended = false, Notes = "Latest preview" },
            // ── Embedding ─────────────────────────────────────────────────
            new() { Id = "text-embedding-004",            DisplayName = "Text Embedding 004",  Capabilities = [ModelCapability.Embedding], IsRecommended = true, Notes = "Latest Gemini embedding model" },
            new() { Id = "embedding-001",                 DisplayName = "Embedding 001",       Capabilities = [ModelCapability.Embedding], IsRecommended = false, Notes = "Legacy" },
        ]
    };

    // ── Zhipu AI (GLM) ────────────────────────────────────────────────────

    public static readonly ProviderCatalog Zhipu = new()
    {
        ProviderType   = "Zhipu",
        DisplayName    = "Zhipu AI (GLM)",
        DefaultBaseUrl = "https://open.bigmodel.cn/api/paas/v4",
        DefaultModelId = "glm-4-plus",
        RequiresApiKey = true,
        Models =
        [
            // ── Text (GLM-4 family) ────────────────────────────────────────
            new() { Id = "glm-4-plus",         DisplayName = "GLM-4 Plus",          Capabilities = [ModelCapability.Text], IsRecommended = true,  Notes = "Flagship — strongest reasoning & instruction following" },
            new() { Id = "glm-4-0520",         DisplayName = "GLM-4 0520",          Capabilities = [ModelCapability.Text], IsRecommended = false },
            new() { Id = "glm-4",              DisplayName = "GLM-4",               Capabilities = [ModelCapability.Text], IsRecommended = false },
            new() { Id = "glm-4-air",          DisplayName = "GLM-4 Air",           Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Efficient balance of quality and speed" },
            new() { Id = "glm-4-airx",         DisplayName = "GLM-4 AirX",          Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Ultra-fast inference" },
            new() { Id = "glm-4-long",         DisplayName = "GLM-4 Long",          Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Extended context (1 M tokens)" },
            new() { Id = "glm-4-flash",        DisplayName = "GLM-4 Flash",         Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Fastest; available on free tier" },
            new() { Id = "glm-4-flash-250414", DisplayName = "GLM-4 Flash (2504)",  Capabilities = [ModelCapability.Text], IsRecommended = false },
            // ── Vision ─────────────────────────────────────────────────────
            new() { Id = "glm-4v-plus",  DisplayName = "GLM-4V Plus",  Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Vision + language understanding" },
            new() { Id = "glm-4v",       DisplayName = "GLM-4V",       Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Vision model (legacy)" },
            // ── Newer GLM ──────────────────────────────────────────────────
            new() { Id = "glm-4.5-air",  DisplayName = "GLM-4.5 Air",  Capabilities = [ModelCapability.Text], IsRecommended = false },
            new() { Id = "glm-4.7",      DisplayName = "GLM-4.7",      Capabilities = [ModelCapability.Text], IsRecommended = false },
            new() { Id = "glm-z1-flash", DisplayName = "GLM-Z1 Flash", Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Thinking / reasoning model" },
            // ── Code ───────────────────────────────────────────────────────
            new() { Id = "codegeex-4",   DisplayName = "CodeGeeX-4",   Capabilities = [ModelCapability.Code], IsRecommended = true,  Notes = "Specialised code assistant (128 k context)" },
            // ── Image ──────────────────────────────────────────────────────
            new() { Id = "cogview-4-250304", DisplayName = "CogView-4",      Capabilities = [ModelCapability.Image], IsRecommended = true,  Notes = "Latest high-quality image generation" },
            new() { Id = "cogview-3-plus",   DisplayName = "CogView-3 Plus", Capabilities = [ModelCapability.Image], IsRecommended = false },
            new() { Id = "cogview-3",        DisplayName = "CogView-3",      Capabilities = [ModelCapability.Image], IsRecommended = false },
            // ── Video ──────────────────────────────────────────────────────
            new() { Id = "cogvideox-v1.5-flash", DisplayName = "CogVideoX 1.5 Flash", Capabilities = [ModelCapability.Video], IsRecommended = true, Notes = "Text-to-video generation" },
        ]
    };

    // ── Ollama (local) ────────────────────────────────────────────────────

    public static readonly ProviderCatalog Ollama = new()
    {
        ProviderType   = "Ollama",
        DisplayName    = "Ollama (Local)",
        DefaultBaseUrl = "http://localhost:11434",
        DefaultModelId = "llama3.2",
        RequiresApiKey = false,
        Models =
        [
            // Popular pull-and-run models. Custom ID also accepted (any `ollama pull <name>`).
            new() { Id = "llama3.2",        DisplayName = "Llama 3.2",          Capabilities = [ModelCapability.Text], IsRecommended = true,  Notes = "Meta's latest Llama; popular general model" },
            new() { Id = "llama3.1",        DisplayName = "Llama 3.1",          Capabilities = [ModelCapability.Text], IsRecommended = false },
            new() { Id = "llama3.2-vision", DisplayName = "Llama 3.2 Vision",   Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Multimodal vision+text" },
            new() { Id = "mistral",         DisplayName = "Mistral 7B",         Capabilities = [ModelCapability.Text], IsRecommended = false },
            new() { Id = "mistral-nemo",    DisplayName = "Mistral Nemo",       Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "12B — strong multilingual" },
            new() { Id = "qwen2.5",         DisplayName = "Qwen 2.5",           Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Alibaba — strong coding & math" },
            new() { Id = "qwen2.5-coder",   DisplayName = "Qwen 2.5 Coder",    Capabilities = [ModelCapability.Code], IsRecommended = false, Notes = "Specialised code generation" },
            new() { Id = "deepseek-r1",     DisplayName = "DeepSeek R1",        Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Open reasoning model" },
            new() { Id = "phi4",            DisplayName = "Phi-4",              Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Microsoft — small but capable" },
            new() { Id = "gemma2",          DisplayName = "Gemma 2",            Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Google open-weights" },
            new() { Id = "gemma3",          DisplayName = "Gemma 3",            Capabilities = [ModelCapability.Text], IsRecommended = false, Notes = "Latest Google open-weights" },
            new() { Id = "nomic-embed-text",DisplayName = "Nomic Embed Text",   Capabilities = [ModelCapability.Embedding], IsRecommended = true, Notes = "Local text embeddings" },
        ]
    };

    // ── Mock ──────────────────────────────────────────────────────────────

    public static readonly ProviderCatalog Mock = new()
    {
        ProviderType   = "Mock",
        DisplayName    = "Mock (Built-in)",
        DefaultBaseUrl = null,
        DefaultModelId = "mock-v1",
        RequiresApiKey = false,
        Models =
        [
            new() { Id = "mock-v1", DisplayName = "Mock v1", Capabilities = [ModelCapability.Text], IsRecommended = true, Notes = "Scripted demo responses — no API key required" },
        ]
    };

    // ── Aggregate list (declared AFTER all entries so they are initialised first) ──

    public static IReadOnlyList<ProviderCatalog> All { get; } =
        [Anthropic, OpenAI, Gemini, Zhipu, Ollama, Mock];

    public static ProviderCatalog? GetByType(string providerType) =>
        All.FirstOrDefault(c =>
            c.ProviderType.Equals(providerType, StringComparison.OrdinalIgnoreCase));
}
