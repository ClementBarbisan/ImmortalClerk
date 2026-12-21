using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Invents names for civilisations from old-sounding syllables (Velmaria, Tharadun, Isolis...), each one
/// different from the others in the game.
/// </summary>
public static class CivilisationNames
{
    private static readonly string[] Starts =
    {
        "Al", "Am", "Ar", "Bel", "Cal", "Cor", "Dar", "El", "Est", "Fal", "Hel", "Ir", "Is", "Kar", "Lir",
        "Mar", "Mel", "Nar", "Or", "Os", "Pel", "Sar", "Sel", "Tal", "Thar", "Ul", "Val", "Vel", "Zar"
    };

    private static readonly string[] Middles = { "a", "e", "i", "o", "ae", "ia", "au", "an", "el", "or", "" };

    private static readonly string[] Ends =
    {
        "ria", "nia", "thos", "dor", "mar", "lis", "ven", "rath", "sia", "dun", "mere", "quen", "tis", "ra",
        "on", "eth", "wyn", "gard"
    };

    private static readonly HashSet<string> Used = new HashSet<string>();

    /// <summary>Marks a name as taken (a civilisation loaded from a save keeps its own).</summary>
    public static void Reserve(string name)
    {
        if (!string.IsNullOrEmpty(name))
            Used.Add(name);
    }

    /// <summary>A new name no other civilisation of this game has.</summary>
    public static string Generate()
    {
        for (int attempt = 0; attempt < 200; attempt++)
        {
            string name = Starts[Random.Range(0, Starts.Length)] + Middles[Random.Range(0, Middles.Length)] +
                          Ends[Random.Range(0, Ends.Length)];
            // Avoid doubled letters where the syllables meet (Ellis, Arra) and names too short or long.
            if (name.Length < 5 || name.Length > 10 || HasTripleConsonant(name) || HasDoubledVowel(name))
                continue;
            if (Used.Add(name))
                return name;
        }
        string fallback = "Civilisation " + (Used.Count + 1);
        Used.Add(fallback);
        return fallback;
    }

    private static bool IsVowel(char c)
    {
        return "aeiouy".IndexOf(char.ToLowerInvariant(c)) >= 0;
    }

    private static bool HasTripleConsonant(string name)
    {
        for (int i = 2; i < name.Length; i++)
            if (!IsVowel(name[i]) && !IsVowel(name[i - 1]) && !IsVowel(name[i - 2]))
                return true;
        return false;
    }

    private static bool HasDoubledVowel(string name)
    {
        for (int i = 1; i < name.Length; i++)
            if (IsVowel(name[i]) && char.ToLowerInvariant(name[i]) == char.ToLowerInvariant(name[i - 1]))
                return true;
        return false;
    }
}
