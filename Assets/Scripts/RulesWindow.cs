using TMPro;
using UnityEngine;

/// <summary>
/// The rules of the game, opened from the start menu. The numbers told here are the defaults of the
/// components named beside them: change both together.
/// </summary>
public static class RulesWindow
{
    private static readonly string[,] Rules =
    {
        { "Your part",
            "You are the immortal clerk. You never rule the civilisations of the world: you speak to them, and your words " +
            "shape what they believe, discover and become. The years pass by themselves; the buttons at the bottom right " +
            "stop the years or hurry them." },
        { "Speaking",
            "Click a civilisation's name on the map to visit it. Choose a subject, a verb and an object, then Submit. Each word " +
            "leans towards religion, social life, science or conquest, and moves the civilisation that way. A word they have " +
            "heard too often lately moves them less." },
        // CivilisationTalk: _mishearUnder. Secrets.
        { "What they answer",
            "A civilisation answers every sentence, in its own way. Under 60 trust, it sometimes hears one word wrong, and acts on what " +
            "it heard. And some sentences are <b>secret</b>: they make something unexpected happen, and some raise a monument " +
            "on the map. The collection, opened from the start menu or the achievements, gives a clue for each." },
        { "Discoveries",
            "Each word belongs to a category. When the verb's and the object's categories together lead to something new, " +
            "the civilisation starts to research it. A discovery brings a new category and its words, and a second word " +
            "if they trusted you above 50 when the research began. The Tree shows what is within reach; a hint costs a " +
            "little trust." },
        { "Ideas",
            "Some discoveries are ideas: greed, altruism, stoicism, anarchism... They keep pulling a civilisation's leanings, " +
            "and weigh on its wars, its alliances and its faith." },
        // Territory.highValue, Civilisation.CheckCollapse.
        { "The four leanings",
            "From 60, a leaning acts on the world. <b>Religion</b> converts neighbouring lands. <b>Social life</b> makes " +
            "trust grow. <b>Science</b> protects lands from conquest. <b>Conquest</b> takes the lands of others. " +
            "Leanings that go very far also close some words. Beware of extremes: a civilisation whose leaning reaches 100, or " +
            "falls to almost nothing, is lost." },
        // CivilisationLife: RefusesUnder, _neglectAfter, NeglectFloor.
        { "Trust",
            "The more trust, the more your words move them. It is high when the four leanings are balanced, and it grows when " +
            "you answer their wishes. It drops when you go against what they are, leave a wish unanswered, or don't speak " +
            "to them for 45 years: it then fades a little each year, until you speak again. Under 10 they no longer listen; near 0 they turn away for good." },
        { "Wishes and disasters",
            "A civilisation sometimes asks for something: answer with a sentence using the right kind of words, and they will trust " +
            "you more and learn an extra word. Droughts, plagues and other disasters strike too: the right discovery " +
            "protects them. They follow the state of the land: a healthy one brings rich harvests, a worn one brings droughts, sickness " +
            "and above all famine, more often and harder. Once the land is dead, nothing protects from famine." },
        // Habitat.cs: Living, Wear, Ease, tired, patience, unlivable, raftDistance.
        { "The land",
            "Each biome is more or less livable: plains and forests are kind, deserts and tundra harsh and fragile. What a civilisation " +
            "discovers wears its land out, industry and chemistry most of all; ecology heals it. Ideas count too: greed, hedonism or " +
            "nihilism ruin the land, while altruism, stoicism or humanism let it heal. Irrigation, " +
            "architecture and medicine make harsh lands easier. Worn lands turn to dust on the map, and a civilisation whose land " +
            "stays under 50% for about 15 years moves its city to a better one. Under 35% it leaves at once, even by raft to a " +
            "near coast. Without a better land in reach, it stays and suffers. Its journal tells how livable its land is." },
        { "Word keepers",
            "Now and then a word keeper appears on the map. Choose the word it means: if you are right, every civilisation " +
            "learns it." },
        // Diplomacy: trustToAsk, truceYears, envoyTrust, yearsBetweenEnvoys.
        { "War and peace",
            "Once they know herding, civilisations send caravans to those they can walk to, and with ships or flight, expeditions anywhere, " +
            "which end in alliances or in wars. " +
            "Allies teach each other words, and never take each other's lands. " +
            "A civilisation's Relations show its allies and enemies. If it trusts you at 50 or more, you can have it ask for peace, " +
            "which brings a truce of 25 years, or leave an alliance. Either costs a little trust. An enemy with 60 or more in " +
            "conquest refuses peace, unless it trusts you at 50 too." },
        { "Envoys",
            "From the Relations too, a civilisation that trusts you at 30 or more can send an envoy with three words of your choice, every " +
            "12 years. Kind words can end a war or make an ally, if they live on the same land or one of the two knows ships or flight. Harsh ones can " +
            "start a war or end an alliance. Others just puzzle everybody." },
        // Ruins.cs: Territory.oldRuins, artefactsEach.
        { "Old ruins",
            "Civilisations lived here long before yours. Those who find their ruins dig up artefacts, and read new words on the walls. But " +
            "nobody knows what really happened there: each civilisation tells it from what it is and what it has discovered, so two civilisations never " +
            "agree about the same ruins. As it learns more, it changes its mind and tells the story again. Click ruins on the map to compare their stories." },
        // Relics.cs: _forgottenAfter, _yearsBetweenExhibitions.
        { "Relics and museums",
            "What a civilisation digs up is under Relics, in its window. Nobody knows what these things really are: each civilisation says what it sees in them, through its values and discoveries, and decorates their picture with its own story. Without <b>history</b>, relics are forgotten after 80 years. " +
            "<b>Archaeology</b> finds ruins and artefacts twice as fast, and finds forgotten relics again. A <b>museum</b> shows them every " +
            "25 years, which earns trust and teaches the allies a word. An <b>archive</b> reads new words in the old stories, and keeps " +
            "what the other civilisations say too. Whoever conquers a civilisation takes its relics and explains them again; what the finders said stays on the label." },
        { "Your secret task",
            "Each world gives you a task of your own: see Task, at the bottom right. When it is done, every civilisation trusts you more and " +
            "learns an extra word, and you are given another. You can ask for a different one." },
        // Player: peaceYears.
        { "How to win",
            "<b>The stars</b>: a civilisation discovers space flight.\n" +
            "<b>One crown</b>: one civilisation has conquered all the others.\n" +
            "<b>One faith</b>: one civilisation has converted all the others.\n" +
            "<b>The Great Peace</b>: all the civilisations stay allied for 80 years.\n" +
            "<b>The Library</b>: together, the civilisations have discovered everything but space flight.\n" +
            "<b>The Keepers of the Past</b>: one civilisation that knows history has found all the old ruins of the world, and dug up everything in them." },
        // Player: unheardYears, ashesYears.
        { "How to lose",
            "<b>Silence</b>: every civilisation is gone.\n" +
            "<b>Unheard</b>: for 15 years, no civilisation trusts you enough to listen.\n" +
            "<b>Ashes</b>: more than half of the civilisations are at war for about 100 years." },
        { "Saving",
            "The game saves itself every few seconds. Menu goes back to the start menu, where Continue takes it up again. Start begins a new game, " +
            "which replaces the saved one. Achievements and the secret sentences you found are kept from one game to the next. Reset erases all of it. When a world ends, its history can be saved as a picture." },
    };

    private static UiKit.Window _window;

    public static void Open()
    {
        Transform canvas = UiKit.RootCanvas();
        if (canvas == null)
            return;
        if (_window == null || _window.root == null)
        {
            _window = UiKit.MakeWindow(canvas, "Rules", new Vector2(0.12f, 0.06f), new Vector2(0.88f, 0.94f));
            UiKit.OnTop(_window.root, 80);
            _window.title.text = "How to play";
            for (int i = 0; i < Rules.GetLength(0); i++)
            {
                if (i > 0)
                    UiKit.Rule(_window.content);
                UiKit.Text(_window.content, "Title", "<b>" + Rules[i, 0] + "</b>", 22f);
                UiKit.Text(_window.content, "Rule", Rules[i, 1], 18f);
            }
        }
        _window.content.anchoredPosition = Vector2.zero;
        _window.root.SetActive(true);
    }
}
