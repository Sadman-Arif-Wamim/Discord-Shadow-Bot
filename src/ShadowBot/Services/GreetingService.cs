namespace ShadowBot.Services;

/// <summary>Picks a random greeting or farewell.</summary>
public sealed class GreetingService(Random random)
{
    public static IReadOnlyList<string> Greetings { get; } =
    [
        "What's up?",
        "How are you doing?",
        "Hi! How can I help you today?",
        "Ayo! What do you need?",
        "Yello! Your wish is my command.",
        "Sorry, I'm busy today.",
        "No replies for you.",
    ];

    public static IReadOnlyList<string> Farewells { get; } =
    [
        "See you soon!",
        "See you later, alligator!",
        "Bye, Felicia!",
        "We're really going to miss trying to avoid you around here.",
        "Thank goodness you're leaving.",
    ];

    public string Hello(string mention) => $"{Pick(Greetings)} {mention}";

    public string Goodbye(string mention) => $"{Pick(Farewells)} {mention}";

    private string Pick(IReadOnlyList<string> options) => options[random.Next(options.Count)];
}
