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
            "You are the immortal clerk. You never rule the peoples of the world: you speak to them, and your words " +
            "shape what they believe, discover and become. One second is one year; the buttons at the bottom right " +
            "stop the years or hurry them." },
        { "Speaking",
            "Click a people's name on the map to visit it. Choose a subject, a verb and an object, then Submit. Each word " +
            "leans towards religion, social life, science or conquest, and moves the people that way. A word they have " +
            "heard too often lately moves them less." },
        { "Discoveries",
            "Each word belongs to a category. When the verb's and the object's categories together lead to something new, " +
            "the people starts to research it. A discovery brings a new category and its words, and a second word " +
            "if they trusted you above 50 when the research began. The Tree shows what is within reach; a hint costs a " +
            "little trust." },
        { "Ideas",
            "Some discoveries are ideas: greed, altruism, stoicism, anarchism... They keep pulling a people's leanings, " +
            "and weigh on its wars, its alliances and its faith." },
        // Territory.highValue, Civilisation.CheckCollapse.
        { "The four leanings",
            "From 60, a leaning acts on the world. <b>Religion</b> converts neighbouring lands. <b>Social life</b> makes " +
            "trust grow. <b>Science</b> protects lands from conquest. <b>Conquest</b> takes the lands of others. " +
            "Leanings that go very far also close some words. Beware of extremes: a people whose leaning reaches 100, or " +
            "falls to almost nothing, is lost." },
        // CivilisationLife: RefusesUnder, _neglectAfter, NeglectFloor.
        { "Trust",
            "The more trust, the more your words move them. It is high when the four leanings are balanced, and it grows when " +
            "you answer their wishes. It drops when you go against what they are, leave a wish unanswered, or don't speak " +
            "to them for 30 years. Under 10 they no longer listen; near 0 they turn away for good." },
        { "Wishes and disasters",
            "A people sometimes asks for something: answer with a sentence using the right kind of words, and they will trust " +
            "you more and learn an extra word. Droughts, plagues and other disasters strike too: the right discovery " +
            "protects them." },
        { "Word keepers",
            "Now and then a word keeper appears on the map. Choose the word it means: if you are right, every people " +
            "learns it." },
        { "War and peace",
            "Once they know ships or flight, peoples send expeditions, which end in alliances or in wars. " +
            "Allies teach each other words, and never take each other's lands." },
        // Player: peaceYears.
        { "How to win",
            "<b>The stars</b>: a people discovers space flight.\n" +
            "<b>One crown</b>: one people has conquered all the others.\n" +
            "<b>One faith</b>: one people has converted all the others.\n" +
            "<b>The Great Peace</b>: all the peoples stay allied for 50 years.\n" +
            "<b>The Library</b>: together, the peoples have discovered everything but space flight." },
        // Player: unheardYears, ashesYears.
        { "How to lose",
            "<b>Silence</b>: every people is gone.\n" +
            "<b>Unheard</b>: for 15 years, no people trusts you enough to listen.\n" +
            "<b>Ashes</b>: more than half of the peoples are at war for about 100 years." },
        { "Saving",
            "The game saves itself every few seconds. Menu goes back to the start menu, where Continue takes it up again. Start begins a new game, " +
            "which replaces the saved one. Achievements are kept from one game to the next. Reset erases both the saved game and the achievements." },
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
