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
            "stop the years or hurry them. The world is a planet: drag it to turn it, and use the wheel to come closer. The Tutorial, on the " +
            "start menu, guides you through your first sentence." },
        { "Speaking",
            "Click a civilisation's name on the map to visit it. Choose a subject, a verb and an object, then Submit. Each word " +
            "leans towards religion, social life, science or conquest, and moves the civilisation that way. A word they have " +
            "heard too often lately moves them less." },
        // SentenceLook.
        { "The style of new words",
            "When a sentence of yours teaches a civilisation a new word, its window takes the style of that sentence: gold for " +
            "religion, terracotta for social life, blue for science, stone and dark red for conquest, or a mix of two. Emblems and " +
            "ornaments come with more discoveries, so each civilisation ends up with a style of its own. Their pictures are painted " +
            "in the manner of real civilisations: Maya, Inca, Egyptian, Greek, Indian, Chinese, Japanese, Persian, Celtic or West African." },
        // CivilisationTalk: _mishearUnder. Secrets.
        { "What they answer",
            "A civilisation answers every sentence, in its own way. Under 60 trust, it sometimes hears one word wrong, and acts on what " +
            "it heard. And some sentences are <b>secret</b>: they make something unexpected happen, and some raise a monument " +
            "on the map. The collection, opened from the start menu or the achievements, gives a clue for each." },
        // CivilisationMind: _mindFrom, _foreignWord. SelfPortraits.
        { "They are what they learned",
            "Your sentences shape how a civilisation understands the next ones. From its second discovery, a word too far from what it knows " +
            "is taken for the nearest thing it does know: a small picture on the word shows what it will understand. You only have " +
            "to explain a word once. What it knows best also weighs on the words it learns, so the same sentence doesn't teach the same thing to " +
            "everyone. The <b>building</b> beside its journal is how it sees itself, the house of all it knows: the first stone comes with the first discovery, and " +
            "each age builds on the one before. Click it to see how it grew. When the world ends, each civilisation tells its story as it sees " +
            "it, and the clerk's mirror shows what your own words say about you." },
        { "Discoveries",
            "Each word belongs to a category. When the verb's and the object's categories together lead to something new, " +
            "the civilisation starts to research it. A discovery brings a new category, with the word of it that " +
            "fits your sentence best: \"sing gods\" leads to music by its hymns, others by its drums. They learn a second one " +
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
            "to them for 45 years: it then fades, faster each year, until you speak again. A sentence gives back half of what silence took, and the rest returns slowly. Under 10 they no longer listen. If it is only because of your silence, a sentence can still win them back; otherwise their door stays closed until they forgive you. Near 0 they turn away for good." },
        { "Wishes and disasters",
            "A civilisation sometimes asks for something: answer with a sentence using the right kind of words, and they will trust " +
            "you more and learn an extra word. Droughts, plagues and other disasters strike too: the right discovery " +
            "protects them. They follow the state of the land: a healthy one brings rich harvests, a worn one brings droughts, sickness " +
            "and above all famine, more often and harder. Once the land is dead, nothing protects from famine." },
        // Population.cs.
        { "The people",
            "The number under each city is how many people live there: green when they are more each year, red when they are fewer. They " +
            "prosper on a healthy land, with a strong social life, allies, and what feeds and heals them: herding, irrigation, cooking, medicine, trade, biology. " +
            "War, famine, plague and long journeys cost lives: a war takes some every year, more against a large or warlike enemy, and each battle for a land takes more. More lands and more discoveries make room for more people, and a land that changes hands takes " +
            "its people with it." },
        // Population.cs: _epidemicYears, _epidemicDeaths, HasGraveyard; Laws.Graves.
        { "Epidemics and graveyards",
            "A plague that finds a people without a <b>graveyard</b> becomes an epidemic: it kills more every year, for 10 to 30 years, and can " +
            "take the very last of them. Small peoples go first. Give them a graveyard before it comes, or while it lasts: <b>mourn</b>, <b>tomb</b> or <b>grave</b> in a " +
            "sentence, or <b>death</b> or <b>stone</b> with <b>dig</b>, <b>engrave</b> or <b>plant</b>. It is a law, so a people that votes can refuse it, though rarely " +
            "during an epidemic. With a graveyard, a plague kills only once. Medicine or biology keeps it away altogether." },
        // Contagion.cs: catchChance, fleeChance, _immuneYears.
        { "The sickness travels",
            "An epidemic leaves with caravans, ships, envoys and nomads, and with those who flee, to their allies first: an ally is a gift and a " +
            "risk. Travellers who carry it are <b>coughing</b>, on the map. A people with the law of <b>the Closed Door</b> lets no sick stranger in, and none of its own sick out, " +
            "but the allies it sends away may not forgive it. It can make that law when it has seen the plague, or when an ally has it. After a plague, a people doesn't catch another from travellers for 40 years." },
        // Schisms.cs: _torn, _tooWide, _holdsTogether, _yearsToPart, _leftBehindChance.
        { "One people becomes two",
            "From the year 60, a people of 1,500 or more can split: when its two strongest leanings are both high and nearly equal, or when its country is very wide. You are told " +
            "20 years before. A social life of 55 or more holds it together, and so does a clear choice between the two leanings. When a people moves to another land, " +
            "some may also refuse to follow. The new people knows most of what you taught the first, but each side keeps words the other lost, and leans its own way: " +
            "they soon understand the same sentence differently. They part as friends, in silence, or at war." },
        // Legends.cs: _legendAfter, _dogmatic, _legendTrust, legendWarChance.
        { "Your words become legends",
            "After 50 years or more, a sentence you said can come back as a proverb, a commandment, a first principle or a war cry, with a word changed on the way, and it " +
            "pushes them a little that way. Laws, in their window, shows what they say and what you said. Say it as they do, and they love you for it. Say what you " +
            "really said, and they correct it, unless their religion is 60 or more: then it is a heresy. Two peoples who tell the same sentence differently may end an " +
            "alliance or go to war over it, and two who tell it the same way become friends." },
        // Laws.cs, CivilisationLaws.cs: _crowded, _strongLeaning, _strongTogether, _weakLeaning, _leaningLawFrom, _votesFrom, _lawOutlives, _yearsPerTrouble.
        { "Laws",
            "What a civilisation goes through can call for a law: too many people on a little land, hunger, war, a plague, a disaster, empty houses, hardly any land left " +
            "or a very wide country, an ally, old relics, or little trust in you. Its sliders call for laws too: one above 60, two above 55 together, or one under 22. Say the right word then, and your sentence becomes a law. On a crowded land, <b>death</b> makes them execute their criminals, or limit the births, " +
            "depending on the verb; other words send settlers away, or build higher. The sliders also change the choice: in the same " +
            "hunger, a learned civilisation (science above 50) can let its fields sleep, and a conquering one can take from its neighbours. A law changes their births, their wars, their research or their land for as long as it lasts, " +
            "and is forgotten about 40 years after its reason is gone. The same words with <b>none</b> repeal it. Crowded or hungry people without a law start to fight. " +
            "From 60 in social life, they <b>vote</b>: they accept a law more easily if they trust you, need it, and if it suits their leanings. See Laws, in their window." },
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
            "New allies teach each other words at once, then another now and then, and never take each other's lands. " +
            "A civilisation's Relations show its allies and enemies, and what each war has cost it. If it trusts you at 50 or more, you can have it ask for peace, " +
            "which brings a truce of 25 years, or leave an alliance. Either costs a little trust. An enemy with 60 or more in " +
            "conquest refuses peace, unless it trusts you at 50 too." },
        { "Envoys",
            "From the Relations too, a civilisation that trusts you at 30 or more can send an envoy with three words of your choice, every " +
            "12 years. Kind words can end a war or make an ally, if they live on the same land or one of the two knows ships or flight. Harsh ones can " +
            "start a war or end an alliance. Others just puzzle everybody." },
        // Diplomacy: expeditionTrust, yearsBetweenSent, exploreLuck, conquestExpeditions.
        { "Expeditions",
            "Civilisations send expeditions of their own, and you can watch them cross the map. From 60 in conquest, they leave far more often. From the Relations, one that trusts you at 30 " +
            "or more also leaves when you ask, every 15 years: to visit another civilisation, to search the ruins of a fallen one, or into " +
            "the unknown, where explorers may find old ruins. They only cross the sea once they know ships or flight; before, they walk where there is land all the way. Those who learn the word \"road\", with architecture, walk faster and further. Beware: the visitors of a warlike civilisation start wars. " +
            "When expeditions of two civilisations pass near each other, they stop and talk in pictures: they may swap words, become allies, or quarrel." },
        // Nomads.cs: nomadsRemember, settleChance.
        { "Nomads",
            "Nomads wander over the lands and carry words from one civilisation to another. An expedition that passes near them stops to talk, and " +
            "behaves as its civilisation leans: high in <b>social life</b>, it trades a word for a word, and some nomads may settle with " +
            "it; in <b>science</b>, it asks for more words and gives as many; in <b>religion</b>, it preaches, and gives more than it learns; " +
            "in <b>conquest</b>, it takes their words and gives nothing, and the nomads avoid it for 45 years. One that leans nowhere is too shy to trade." },
        // Ruins.cs: Territory.oldRuins, artefactsEach.
        { "Old ruins",
            "Civilisations lived here long before yours. Those who find their ruins dig up artefacts, and read new words on the walls. But " +
            "nobody knows what really happened there: each civilisation tells it from what it is and what it has discovered, so two civilisations never " +
            "agree about the same ruins. Watch the map: explorers leave their city on foot, by boat or by balloon, and carry the relic home. As it learns more, it changes its mind and tells the story again. Click ruins on the map to compare their stories." },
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
            "<b>Unheard</b>: for 15 years, no civilisation trusts you enough to listen. This is what happens if you do nothing.\n" +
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
