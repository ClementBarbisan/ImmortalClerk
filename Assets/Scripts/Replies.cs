using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What a people answers right after a sentence, in its own character: from its ideas (greed, stoicism...), its
/// strongest leaning, and how the sentence went down. {s} is the sentence as they heard it, {v} its verb and
/// {o} its object.
/// </summary>
public static class Replies
{
    public enum Mood { Plain, Misheard, Troubled, Answered, Stale, Distrust, Idea, Foreign }

    private static readonly Dictionary<Mood, string[]> ByMood = new Dictionary<Mood, string[]>
    {
        { Mood.Misheard, new[]
        {
            "\"{s}\"? Strange advice. But you are the immortal one.",
            "Did you say \"{s}\"? The people at the back swear you did.",
            "\"{s}\". We wrote it down exactly as you said it. Didn't we?",
            "\"{s}\"! At last, something we can use."
        } },
        { Mood.Foreign, new[]
        {
            "\"{s}\"? Ah, you mean the thing we already do.",
            "We had no word for that, so we used one of ours: \"{s}\".",
            "The young ones think you meant something else. The old ones know you meant \"{s}\".",
            "\"{s}\". It is exactly as we have always seen it."
        } },
        { Mood.Troubled, new[]
        {
            "The children cried when they heard \"{o}\". Must you?",
            "\"{v}\"? That is not how our mothers raised us.",
            "We asked for wisdom, and you bring us \"{o}\".",
            "Say it again, but quieter. And differently."
        } },
        { Mood.Answered, new[]
        {
            "You heard us! We had started to think you were a statue.",
            "\"{o}\"! Yes, that is exactly what we needed.",
            "We asked, and you answered. We will tell our children.",
            "The whole village is dancing. Come back soon."
        } },
        { Mood.Stale, new[]
        {
            "Yes, yes. \"{s}\". You told our grandfathers too.",
            "\"{o}\" again? Our parrot can say it by now.",
            "We know this one. We even have a song about how often you say it.",
            "Immortal, and still only a few stories."
        } },
        { Mood.Distrust, new[]
        {
            "We will think about it. (We will not.)",
            "\"{s}\". And what do you gain from it?",
            "That is what you said last time, and look at us.",
            "Our dog barks when you speak. We trust the dog."
        } },
        { Mood.Idea, new[]
        {
            "\"{v}\"... \"{o}\"... Wait. Nobody move. We have an idea.",
            "Someone just ran out of the room shouting \"{o}\"!",
            "We have never put \"{v}\" and \"{o}\" together. Why have we never done that?",
            "Give us a few years. This will be good, or it will burn."
        } },
    };

    private static readonly string[][] ByLeaning =
    {
        new[]
        {
            "We will ask the gods what they think of \"{o}\".",
            "\"{s}\". It sounds better when we chant it.",
            "The priests nodded. They always nod, but this time slowly.",
            "We lit a candle for \"{o}\". It seemed polite."
        },
        new[]
        {
            "We talked about it all night. There was soup.",
            "\"{s}\"! Everybody has an opinion, and we heard all of them.",
            "The neighbours came to hear it too. They stayed for dinner.",
            "We voted on it. Then we voted on the vote."
        },
        new[]
        {
            "Interesting. How many times must one {v} before it works?",
            "We tested it on Tuesday. We will test it again to be sure.",
            "\"{o}\": noted, measured, and put in a drawer.",
            "Our scholars disagree with \"{s}\", but beautifully."
        },
        new[]
        {
            "\"{o}\"? Where is it, who owns it, and how many guards?",
            "\"{s}\". It will look fine on a shield.",
            "We can {v}. We can {v} harder than anyone.",
            "Our generals listened standing up. That is a compliment."
        },
    };

    private static readonly Dictionary<string, string[]> ByConcept = new Dictionary<string, string[]>
    {
        { "nihilism", new[] { "\"{o}\", nothing... what is the difference?", "We could {v}. We could also not." } },
        { "stoicism", new[] { "So be it.", "\"{s}\". We have endured worse." } },
        { "loneliness", new[] { "Thank you for the visit. You can go now.", "We heard you through the door." } },
        { "scepticism", new[] { "\"{s}\"? Prove it.", "We doubt it. Then we doubted our doubt." } },
        { "greed", new[] { "And what do we earn if we {v}?", "\"{o}\"! How much is one worth?" } },
        { "altruism", new[] { "Wonderful! Who can we give it to?", "And you, are you eating enough?" } },
        { "hope", new[] { "Tomorrow will be even better!", "\"{o}\"! We knew something good was coming." } },
        { "fanaticism", new[] { "It is written now. Nobody may change a letter of \"{s}\".", "Those who do not {v} will hear from us." } },
        { "pride", new[] { "We had already thought of that. First.", "Naturally. Our {o} is the finest there is." } },
        { "curiosity", new[] { "Why \"{o}\"? And why \"why\"?", "And then what happens? And after that?" } },
        { "anarchism", new[] { "Is that an order? Then no. Is it advice? Then maybe.", "Nobody tells us to {v}. We were going to anyway." } },
        { "humanism", new[] { "And who will be better off for it? Good. Then yes.", "Each of us heard \"{s}\" differently, and that is fine." } },
        { "hedonism", new[] { "Does it go well with wine?", "We will {v} after the party. Which party? All of them." } },
        { "fatalism", new[] { "It was written that you would say that.", "\"{s}\". As it had to be." } },
        { "nationalism", new[] { "Is it {o} from here, or foreign {o}?", "We will put it on the flag." } },
        { "nostalgia", new[] { "They used to say \"{s}\" better in the old days.", "Ah, \"{o}\". It makes us think of grandmother." } },
        { "justice", new[] { "Everyone will {v} equally. We have drawn up a table.", "We will hear both sides of \"{o}\"." } },
    };

    private static string _last;

    /// <summary>A line for this people now, never the same twice in a row.</summary>
    public static string Pick(Mood mood, List<Concepts.Concept> concepts, int leaning, List<string> sentence)
    {
        List<string> pool = new List<string>();
        if (mood != Mood.Plain)
            pool.AddRange(ByMood[mood]);
        else
        {
            foreach (Concepts.Concept concept in concepts)
                if (ByConcept.TryGetValue(concept.id, out string[] lines))
                    pool.AddRange(lines);
            // Its ideas speak more often than its leaning, but not always.
            if (pool.Count == 0 || Random.value < 0.35f)
                pool = new List<string>(ByLeaning[Mathf.Clamp(leaning, 0, 3)]);
        }
        if (pool.Count > 1)
            pool.Remove(_last);
        _last = pool[Random.Range(0, pool.Count)];
        return _last.Replace("{s}", string.Join(" ", sentence))
            .Replace("{v}", sentence.Count > 1 ? sentence[1] : "listen")
            .Replace("{o}", sentence.Count > 2 ? sentence[2] : "that");
    }
}
