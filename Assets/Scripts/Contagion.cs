using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Epidemics travel. Whoever leaves a sick people, or visits one, may carry the sickness: caravans, ships, envoys, nomads
/// met on the way, and those who flee, to their allies first. A people with the quarantine law neither lets it in nor lets
/// it out, but an ally whose sick were sent away may not forgive it. A graveyard, medicine and biology work here too.
/// </summary>
public partial class Diplomacy
{
    [Header("Sickness on the road")]
    [Tooltip("Chance that the sickness passes between travellers and those they meet or visit.")]
    [Range(0f, 1f)] public float catchChance = 0.6f;
    [Tooltip("Chance each year that some of a sick people flee to another, its allies first.")]
    [Range(0f, 1f)] public float fleeChance = 0.07f;
    [Tooltip("Share of the people that flees together, at least and at most.")]
    public Vector2 fleeShare = new Vector2(0.03f, 0.07f);
    [Tooltip("Years nomads stay sick.")]
    [Min(1)] public int nomadSickYears = 12;
    [Tooltip("Chance that an alliance ends when the sick of one are sent away by the other.")]
    [Range(0f, 1f)] public float sentAwayBreaks = 0.5f;

    private static readonly Color SickColour = new Color(0.74f, 0.9f, 0.45f);

    private void FallSick(Expedition e)
    {
        if (e.sick)
            return;
        e.sick = true;
        if (e.band != null)
            e.band.camp.sickUntil = Year + nomadSickYears;
        Say(e, e.said);
        Debug.Log("[Epidemics] " + NameOf(e) + (e.band != null ? "" : "'s travellers") + " caught the sickness.");
    }

    /// <summary>Travellers reach a people. True if they were sent away: what they came for doesn't happen.</summary>
    private bool StoppedAtTheDoor(Expedition e)
    {
        Civilisation from = e.from, to = e.to;
        if (to == null)
            return false;
        if (to.done)
        {
            // Nobody is left to take them in.
            e.returns |= e.fleeing > 0;
            return e.fleeing > 0;
        }
        if (!e.sick)
        {
            if (to.Contagious && !e.isEnvoy && Random.value < catchChance)
                FallSick(e);
            return false;
        }
        if (!to.ClosedDoors)
        {
            if (Random.value < catchChance)
                to.CatchPlague((e.fleeing > 0 ? "Those who fled the epidemic of the " : e.isEnvoy ? "An envoy of the " : "Travellers of the ") +
                               from.DisplayName + " people brought a cough with them.", "brought by the " + from.DisplayName + " people");
            return false;
        }
        e.returns = true;
        string broken = "";
        bool friends = AreAllies(from, to);
        if (friends && Random.value < sentAwayBreaks)
            broken = " Their friends won't forget it.";
        Notifications.Instance.AddText(to.DisplayName + " : the doors stay closed. The sick of " + from.DisplayName + " are sent away." + broken);
        to.Chronicle("law", "The doors stayed closed", "Coughing travellers of the " + from.DisplayName +
            " people knocked. By law, nobody opened. The sickness stayed outside, and so did they." + broken);
        from.Chronicle("expedition", "Sent away by " + to.DisplayName, "Their travellers were sick, and the " + to.DisplayName +
            " people wished them a good recovery, through the door." + broken);
        if (broken.Length > 0)
            EndAlliance(from, to, "The " + to.DisplayName + " people had left their sick at the door.",
                "The " + from.DisplayName + " people did not forgive the closed doors.");
        return true;
    }

    /// <summary>Travellers are back: with the sickness, or with those nobody took in.</summary>
    private void BackHome(Expedition e)
    {
        if (e.from == null || e.from.done)
            return;
        if (e.fleeing > 0)
            e.from.Welcome(e.fleeing);
        if (e.sick && !e.from.ClosedDoors && Random.value < catchChance)
            e.from.CatchPlague("Their own travellers came home with a cough.", "brought home by their travellers");
    }

    /// <summary>Travellers who talk on the road stand near enough to catch it.</summary>
    private void ShareSickness(Expedition a, Expedition b)
    {
        if (a.sick == b.sick || Random.value >= catchChance)
            return;
        FallSick(a.sick ? b : a);
    }

    /// <summary>Called each year of an epidemic: some of the people may leave for another one.</summary>
    public void Flee(Civilisation from)
    {
        if (!from.Contagious || Random.value >= fleeChance || _territory == null || !_territory.Ready)
            return;
        List<Civilisation> friends = new List<Civilisation>(), others = new List<Civilisation>();
        foreach (Civilisation civ in FindObjectsByType<Civilisation>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (civ != from && !civ.done && !civ.InEpidemic && !AtWar(from, civ) &&
                (CanSendExpeditions(from) || _territory.SameLand(from, civ)))
                (AreAllies(from, civ) ? friends : others).Add(civ);
        List<Civilisation> pool = friends.Count > 0 ? friends : others;
        if (pool.Count == 0)
            return;
        int many = from.SendAway(Random.Range(fleeShare.x, fleeShare.y));
        if (many <= 0)
            return;
        Civilisation to = pool[Random.Range(0, pool.Count)];
        string count = Civilisation.CountPeople(many);
        Notifications.Instance.AddText(from.DisplayName + " : " + count + " people flee the epidemic towards " + to.DisplayName +
                                       ". Some of them are coughing.");
        from.Chronicle("expedition", "Those who fled", "About " + count + " people left at night for the land of the " + to.DisplayName +
                                                       " people, with what they could carry.");
        Depart(new Expedition { from = from, to = to, purpose = "fleeing to " + to.DisplayName, fleeing = many,
            arrive = () => TakeIn(from, to, many) }, _territory.WayTo(from, _territory.CityAt(to)));
    }

    private static void TakeIn(Civilisation from, Civilisation to, int many)
    {
        if (to.done)
            return;
        to.Welcome(many);
        to.Chronicle("expedition", "Those who fled " + from.DisplayName, "About " + Civilisation.CountPeople(many) + " people of the " +
            from.DisplayName + " people came to ask for a roof, and stayed.");
        to.BorrowWord(from, "Those who fled the " + from.DisplayName + " people brought it with them.");
    }
}

/// <summary>A people and the sickness of others.</summary>
public partial class Civilisation
{
    [Header("Sickness from elsewhere")]
    [Tooltip("Years after a plague during which travellers can't bring it back.")]
    [SerializeField, Min(0)] private int _immuneYears = 40;
    [Tooltip("How many it kills at first, and how long it lasts, beside a plague born at home.")]
    [SerializeField] private Vector2 _broughtPlague = new Vector2(0.5f, 0.6f);

    /// <summary>True if their law keeps the sick inside and the strangers outside.</summary>
    public bool ClosedDoors => LawsInForce.Exists(l => l.id == Laws.Quarantine);

    /// <summary>True if whoever leaves them, or visits them, may carry the sickness away.</summary>
    public bool Contagious => InEpidemic && !ClosedDoors;

    /// <summary>
    /// Somebody brings them the plague. how tells it in the journal, cause in a message. False if it found no one to
    /// sicken: they had it lately, or know how to stop it.
    /// </summary>
    public bool CatchPlague(string how, string cause)
    {
        int year = Player.Instance.turn;
        if (done || InEpidemic || (data.lastPlagueYear > 0 && year - data.lastPlagueYear < _immuneYears))
            return false;
        string protector = Disasters.Protector(Disasters.All.Find(d => d.id == "plague"), data);
        if (protector != null)
        {
            _journal?.Add("disaster", "A cough at the gate", how + " Their " + protector + " stopped it before supper.", protector);
            return false;
        }
        data.lastPlagueYear = Mathf.Max(1, year);
        long alive = People;
        string text = how + DisasterDeaths("plague", _broughtPlague.x);
        bool buried = HasGraveyard;
        text += StartEpidemic(year, alive - People, _broughtPlague.y, cause);
        if (buried)
            Notify(DisplayName + " : the plague, " + cause + ". They bury their dead in the graveyard, and it stops there.");
        _journal?.Add("disaster", "The plague comes from elsewhere", text);
        Sfx.Play(Sfx.Kind.Rumble);
        Debug.Log("[Epidemics] " + DisplayName + ", year " + year + ": the plague, " + cause + (buried ? ", stopped by the graveyard." : "."));
        return true;
    }

    /// <summary>A share of the people leaves. Returns how many, or 0 if too few would be left.</summary>
    public int SendAway(float share)
    {
        long many = System.Math.Min(100000, (long)(People * (double)share));
        if (done || many < 10 || People - many <= 2 * FewestPeople)
            return 0;
        data.people -= many;
        _journal?.ShowLatest();
        return (int)many;
    }

    private bool AllySick()
    {
        foreach (Civilisation other in AllCivilisations())
            if (other != this && other.InEpidemic && Diplomacy.AreAllies(this, other))
                return true;
        return false;
    }
}
