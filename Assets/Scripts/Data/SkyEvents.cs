using System;

public class SkyEvent
{
    public string name, card, text;   // card : clé de la carte garantie dans le booster
    public int month, day, days;      // premier jour et durée ; ne doit pas passer d'une année à l'autre

    // Étoiles filantes : le nom seul (« Ursides ») ne dit rien, on explique ce que c'est
    public string Title => text == null ? Lang.T("Étoiles filantes") : Lang.T(name);
    public string Text => text == null ? Lang.F("Cette nuit, les {0} traversent le ciel", Lang.T(name)) : Lang.T(text);

    public bool IsOn(DateTime date)
    {
        var start = new DateTime(date.Year, month, day);
        return date.Date >= start && date.Date < start.AddDays(days);
    }
}

// Événements liés au vrai ciel : un booster offert par événement, avec la carte à l'honneur garantie.
// Étoiles filantes : calendrier de l'American Meteor Society (le pic bouge d'un jour selon l'année, d'où les 4 jours).
public static class SkyEvents
{
    const string Meteors = null;   // texte commun aux étoiles filantes (SkyEvent.Text)

    public static readonly SkyEvent[] All =
    {
        New(1, 2, 4, "Quadrantides", "constellation:boo", Meteors),
        New(2, 18, 3, "PLUTON", "dwarf:pluto", "18 février 1930 : découverte de Pluton"),
        New(3, 13, 3, "URANUS", "planet:uranus", "13 mars 1781 : découverte d'Uranus"),
        New(4, 12, 3, "GAGARINE", "astronaut:gagarin", "12 avril 1961 : premier humain dans l'espace"),
        New(4, 20, 4, "Lyrides", "constellation:lyr", Meteors),
        New(4, 24, 3, "HUBBLE", "explo:hubble", "24 avril 1990 : lancement du télescope Hubble"),
        New(5, 4, 4, "Êta aquarides", "comet:halley", Meteors),
        New(6, 16, 3, "TERECHKOVA", "astronaut:tereshkova", "16 juin 1963 : première femme dans l'espace"),
        New(7, 20, 3, "APOLLO 11", "explo:apollo-11", "20 juillet 1969 : premiers pas sur la Lune"),
        New(8, 11, 4, "Perséides", "constellation:per", Meteors),
        New(9, 5, 3, "VOYAGER 1", "explo:voyager-1", "5 septembre 1977 : lancement de Voyager 1"),
        New(10, 4, 3, "SPOUTNIK 1", "explo:sputnik-1", "4 octobre 1957 : premier satellite artificiel"),
        New(10, 20, 4, "Orionides", "constellation:ori", Meteors),
        New(11, 15, 4, "Léonides", "constellation:leo", Meteors),
        New(11, 20, 3, "ISS", "explo:iss", "20 novembre 1998 : premier module de l'ISS"),
        New(12, 12, 4, "Géminides", "constellation:gem", Meteors),
        New(12, 20, 4, "Ursides", "constellation:umi", Meteors),
        New(12, 25, 3, "JAMES-WEBB", "explo:jwst", "25 décembre 2021 : lancement du télescope James-Webb"),
    };

    static SkyEvent New(int month, int day, int days, string name, string card, string text) =>
        new SkyEvent { month = month, day = day, days = days, name = name, card = card, text = text };

    public static SkyEvent At(DateTime date) => Array.Find(All, e => e.IsOn(date) && CardDatabase.ByKey(e.card) != null);   // carte absente de la version publique : pas d'événement

    static string Id(SkyEvent e) => DateTime.Now.Year + ":" + e.card;

    public static bool Taken(SkyEvent e) => Save.Data.eventTaken == Id(e);

    // Met le booster en tête de la réserve : c'est le prochain ouvert
    public static bool Take(SkyEvent e)
    {
        if (Taken(e)) return false;
        Save.Data.eventTaken = Id(e);
        Save.Data.specialPacks.Insert(0, Booster.SpecialEvent(e.card));
        Save.Write();
        Stats.Log("recompense", ("type", "evenement"));
        return true;
    }
}
