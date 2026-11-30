namespace FraktionPerfekt.Application.Betrieb;

/// <summary>Eine Sicherung der Datenbank mit Prüfsumme und Ergebnis des Wiederherstellungstests.</summary>
public sealed record Sicherungseintrag(string Datei, DateTimeOffset Am, long Bytes, string Sha256, bool? Wiederherstellbar, string? Pruefergebnis, string? Migration);

/// <summary>
/// Datensicherung (aus VhsPerfekt übernommen): pg_dump (konsistent im laufenden Betrieb) mit SHA-256,
/// anschließendem Wiederherstellungstest (pg_restore in eine Wegwerf-Datenbank, Datenstand vergleichen) und Aufbewahrung der
/// letzten N Sicherungen. Rechte: Administration (oder die Automatik).
/// </summary>
public interface ISicherung
{
    Task<Sicherungseintrag> SichernAsync(CancellationToken abbruch = default);

    Task<IReadOnlyList<Sicherungseintrag>> ListeAsync(CancellationToken abbruch = default);

    /// <summary>Wiederherstellungstest einer vorhandenen Sicherung (ohne die laufende Datenbank zu verändern).</summary>
    Task<Sicherungseintrag> PruefenAsync(string datei, CancellationToken abbruch = default);
}
