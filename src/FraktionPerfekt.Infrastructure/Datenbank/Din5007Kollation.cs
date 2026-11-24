namespace FraktionPerfekt.Infrastructure.Datenbank;

/// <summary>
/// Collation „DIN5007_2“ für Namenslisten (DIN 5007-2: ä = ae, ö = oe, ü = ue, ß = ss): in PostgreSQL eine ICU-Collation
/// (de-DE, Telefonbuch-Sortierung), angelegt per Migration. Es gibt keinen gespeicherten Sortierschlüssel; Spalten und Index der Namen
/// tragen diese Collation, sortiert wird in SQL. Anders als früher in SQLite kennt jedes Werkzeug (psql, pg_dump) die Collation.
/// </summary>
public static class Din5007Kollation
{
    public const string Name = "DIN5007_2";

    public const string Locale = "de-DE-u-co-phonebk";
}
