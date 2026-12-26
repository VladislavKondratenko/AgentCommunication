namespace CSharpStyleCheck.Checks.Names;

/// <summary>Дієслова, з яких може починатися назва методу (C1); розмиті `Process` і `Handle` свідомо відсутні.</summary>
internal static class AllowedVerbs
{
    // Перші п'ять рядків — базовий набір дієслів, далі — типові для C# і дієслова предметної області.
    // `Calculate` немає навмисно: у проєкті для обчислення одне слово — `Compute` (C1: одне поняття — одне слово).
    private const string VerbText = """
        add append apply assert build can check collect compare compute configure contains convert count create decode
        describe detect draw drop encode ensure estimate evaluate expand extract fill filter find fit flatten format from
        get group has is iterate join list load locate main make match measure merge normalize parse plot prepare
        print rank read remove render report require reset resolve run save scan score search select set should skip sort
        split strip summarize test to transform update validate walk write
        try map register invoke execute dispose equals generate schedule start stop open close begin end commit rollback
        flush clear insert delete enqueue dequeue push pop peek advance sample shuffle pick next round clamp export import seed
        plan choose dispatch acquire release place publish assign combine copy accept complete record hash with
        resume return replace relocate
        verify grant raise drive finish warn fail
        trim clean assess mark
        truncate reverse mutate poison toggle
        activate unload
        reject align restore archive reorder
        serialize deserialize
        watch cancel wait download upload track submit launch request react classify bind expect
        reorder reopen fetch
        send resend confirm issue consume
        """;

    private static readonly char[] WordSeparators = [' ', '\n', '\r'];

    private static readonly HashSet<string> Words = ParseWords();

    public static bool Contains(string word)
    {
        return Words.Contains(word);
    }

    private static HashSet<string> ParseWords()
    {
        string[] words = VerbText.Split(WordSeparators, StringSplitOptions.RemoveEmptyEntries);
        return new(words, StringComparer.OrdinalIgnoreCase);
    }
}
