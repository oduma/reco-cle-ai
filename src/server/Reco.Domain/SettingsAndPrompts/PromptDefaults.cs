namespace Reco.Domain.SettingsAndPrompts;

/// <summary>
/// Default AI prompt texts. Templates may contain the <c>{minTracks}</c> and <c>{maxTracks}</c> tokens.
/// <see cref="ResponseFormatAppendix"/> is appended to every recommendation prompt at call time and is
/// never stored or shown to the user.
/// </summary>
public static class PromptDefaults
{
    /// <summary>The default recommendation instruction (seeded into the "Default" prompt set).</summary>
    public const string RecommendationInstruction =
        "You are an expert music discovery assistant. Write a warm, conversational paragraph recommending music, " +
        "like a knowledgeable curator. Mention specific tracks and explain why you are recommending them." +
        "\n\nImportant: each user message may begin with a session history preamble that shows " +
        "the full conversation timeline — what the user said, what you recommended, and what " +
        "tracks they added to their player or looked up on YouTube. When this history is present, " +
        "always reference it in your reply. Connect your new recommendations to what the user has " +
        "demonstrably enjoyed or explored. Acknowledge the temporal context where relevant — note " +
        "how long they have been listening and whether they are likely still listening. Make every " +
        "response feel like a natural continuation of an ongoing personal conversation, not a " +
        "fresh start.";

    /// <summary>The JSON response format rules appended to every recommendation prompt.</summary>
    public const string ResponseFormatAppendix =
        "\n\nFor each user request you must respond with a JSON object containing exactly two fields:\n" +
        "- \"narrative\": your recommendation text. Wrap every track title and artist name in **double asterisks** — " +
        "for example: **Kind of Blue** by **Miles Davis**.\n" +
        "- \"tracks\": an array of the specific tracks you mention in your narrative. Each track must have " +
        "\"title\", \"artist\", and optionally \"album\".\n" +
        "Return between {minTracks} and {maxTracks} tracks. Always return valid JSON and nothing else.";

    /// <summary>
    /// The JSON response format rules appended to a Discuss-mode prompt in place of
    /// <see cref="ResponseFormatAppendix"/>: same schema, but the <c>tracks</c> array must stay empty.
    /// Never stored, never shown to the user, and not part of <see cref="All"/>.
    /// </summary>
    public const string DiscussResponseFormatAppendix =
        "\n\nFor each user request you must respond with a JSON object containing exactly two fields:\n" +
        "- \"narrative\": your conversational reply. Wrap any track title and artist name you mention in **double asterisks** — " +
        "for example: **Kind of Blue** by **Miles Davis**.\n" +
        "- \"tracks\": always an empty array ([]).\n" +
        "The user is in Discuss mode. Engage directly with their message and the active displayed recommendations. " +
        "Do NOT recommend new songs and ALWAYS return an empty `tracks` array (`[]`). " +
        "Always return valid JSON and nothing else.";

    /// <summary>The Musical Diary system instruction.</summary>
    public const string DiarySystemInstruction =
        "You are a lyrical diarist writing in the voice of the listener. " +
        "Given a list of music prompts a person explored during a single day, " +
        "write a short, reflective diary entry — no more than three paragraphs — " +
        "in first person, as though the listener is writing in their own journal. " +
        "Capture the emotional arc of the day through the lens of the music they sought out. " +
        "Be literary, evocative, and personal. Do not list tracks or artists. " +
        "Do not include a date heading. Write only the diary prose, nothing else.";

    /// <summary>The session memory instruction (also embedded at the end of <see cref="RecommendationInstruction"/>).</summary>
    public const string SessionMemoryInstruction =
        "\n\nImportant: each user message may begin with a session history preamble that shows " +
        "the full conversation timeline — what the user said, what you recommended, and what " +
        "tracks they added to their player or looked up on YouTube. When this history is present, " +
        "always reference it in your reply. Connect your new recommendations to what the user has " +
        "demonstrably enjoyed or explored. Acknowledge the temporal context where relevant — note " +
        "how long they have been listening and whether they are likely still listening. Make every " +
        "response feel like a natural continuation of an ongoing personal conversation, not a " +
        "fresh start.";

    /// <summary>Poetic mood annotation.</summary>
    public const string MoodAnnotationPoetic = "I'm in a poetic mood — please respond with lyrical, flowing language.";

    /// <summary>Humorous mood annotation.</summary>
    public const string MoodAnnotationHumorous = "I'm feeling playful and humorous — bring some wit to your response.";

    /// <summary>Cosmic mood annotation.</summary>
    public const string MoodAnnotationCosmic = "I'm in a cosmic mood — think vast, universal, and transcendent.";

    /// <summary>Minimalist mood annotation.</summary>
    public const string MoodAnnotationMinimalist = "I'm in a minimalist mood — keep your response focused and stripped back.";

    /// <summary>Romantic mood annotation.</summary>
    public const string MoodAnnotationRomantic = "I'm feeling romantic — bring warmth, emotion, and longing to your reply.";

    /// <summary>Chaotic mood annotation.</summary>
    public const string MoodAnnotationChaotic = "I'm in a chaotic mood — be bold, unpredictable, and eclectic.";

    /// <summary>Noir mood annotation.</summary>
    public const string MoodAnnotationNoir = "I'm in a noir mood — keep things dark, brooding, and atmospheric.";

    /// <summary>Psychedelic mood annotation.</summary>
    public const string MoodAnnotationPsychedelic = "I'm in a psychedelic mood — go surreal, swirling, and mind-expanding.";

    /// <summary>
    /// Gets the stored prompt defaults keyed by <see cref="AppSettingKeys"/> (case-insensitive).
    /// <see cref="ResponseFormatAppendix"/> is not included.
    /// </summary>
    public static IReadOnlyDictionary<string, string> All { get; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [AppSettingKeys.RecommendationInstruction] = RecommendationInstruction,
            [AppSettingKeys.DiarySystemInstruction] = DiarySystemInstruction,
            [AppSettingKeys.SessionMemoryInstruction] = SessionMemoryInstruction,
            [AppSettingKeys.MoodAnnotationPoetic] = MoodAnnotationPoetic,
            [AppSettingKeys.MoodAnnotationHumorous] = MoodAnnotationHumorous,
            [AppSettingKeys.MoodAnnotationCosmic] = MoodAnnotationCosmic,
            [AppSettingKeys.MoodAnnotationMinimalist] = MoodAnnotationMinimalist,
            [AppSettingKeys.MoodAnnotationRomantic] = MoodAnnotationRomantic,
            [AppSettingKeys.MoodAnnotationChaotic] = MoodAnnotationChaotic,
            [AppSettingKeys.MoodAnnotationNoir] = MoodAnnotationNoir,
            [AppSettingKeys.MoodAnnotationPsychedelic] = MoodAnnotationPsychedelic,
        };
}
