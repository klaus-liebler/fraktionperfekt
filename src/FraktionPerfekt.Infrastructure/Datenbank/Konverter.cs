using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FraktionPerfekt.Infrastructure.Datenbank;

/// <summary>
/// Speicherformate in PostgreSQL (Datenbank-Regeln 4 und 5, seit 25.11.2026; vorher SQLite mit Zahlen und BLOBs): Ids als <c>uuid</c>
/// (UUIDv7, zeitlich sortiert), Kalendertage als <c>date</c> (offenes Ende 9999-12-31), Zeitpunkte als <c>timestamptz</c> in UTC, auf
/// Millisekunden gekürzt (gleiche Werte nach dem Lesen, egal ob aus Datenbank oder Arbeitsspeicher). Termine sind Wanduhrzeiten des
/// Mandanten; gespeichert wird der eindeutige UTC-Zeitpunkt – je Wert mit dem an diesem Tag gültigen Versatz.
/// </summary>
public static class Speicherformate
{
    public static DateTimeOffset Utc(DateTimeOffset z)
    {
        var ticks = z.UtcTicks - (z.UtcTicks % TimeSpan.TicksPerMillisecond);
        return new DateTimeOffset(ticks, TimeSpan.Zero);
    }

    public static DateTimeOffset TerminNachUtc(DateTime ortszeit) => Utc(Application.Gemeinsam.Ortszeit.Zeitpunkt(ortszeit));

    public static DateTime TerminAusUtc(DateTimeOffset utc) => Application.Gemeinsam.Ortszeit.AlsOrtszeit(utc);
}

/// <summary>Zeitpunkte nur in UTC, auf Millisekunden gekürzt (Datenbank-Regel 5).</summary>
public sealed class ZeitpunktInUtc() : ValueConverter<DateTimeOffset, DateTimeOffset>(z => Speicherformate.Utc(z), z => z);

/// <summary>
/// Termine mit Uhrzeit: im Programm Wanduhrzeit (Ortszeit des Mandanten), gespeichert als UTC-Zeitpunkt – je Wert einzeln mit dem
/// an diesem Tag gültigen Versatz umgerechnet (Serientermine bleiben über die Zeitumstellung auf derselben Ortszeit).
/// </summary>
public sealed class OrtszeitInUtc() : ValueConverter<DateTime, DateTimeOffset>(d => Speicherformate.TerminNachUtc(d), u => Speicherformate.TerminAusUtc(u));
