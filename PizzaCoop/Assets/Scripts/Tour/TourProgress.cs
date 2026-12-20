using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The player's progress on the tour (story 019): for each shift id, the best stars and the most deliveries. A worse
/// result never overwrites a better one. Ids the game no longer knows are kept. Written as JSON with a version number;
/// ids, stars and counts only, plus whether the players of this save slot saw the how-to (story 037). Plain data: <see cref="SavedProgress"/> reads and writes it.
/// </summary>
public class TourProgress
{
    /// <summary>The version written into the file.</summary>
    public const int Version = 1;

    /// <summary>What a result changed.</summary>
    public struct RecordResult
    {
        /// <summary>More stars than the shift had before.</summary>
        public bool BetterStars;
        /// <summary>More deliveries than the shift had before.</summary>
        public bool MoreDeliveries;
    }

    [Serializable]
    private class ShiftRecord
    {
        public string id;
        public int stars;
        public int deliveries;
    }

    [Serializable]
    private class SaveData
    {
        public int version;
        public bool seenHowTo;
        public List<ShiftRecord> shifts;
    }

    private readonly Dictionary<string, ShiftRecord> _records = new Dictionary<string, ShiftRecord>();

    /// <summary>True once the players of this slot saw the first-run How to Play cards (story 037: per slot, not per PC).</summary>
    public bool SeenHowTo;

    /// <summary>Best stars of the shift (0 when never played).</summary>
    public int StarsOf(string id) => id != null && _records.TryGetValue(id, out ShiftRecord r) ? r.stars : 0;

    /// <summary>Most deliveries of the shift (0 when never played).</summary>
    public int DeliveriesOf(string id) => id != null && _records.TryGetValue(id, out ShiftRecord r) ? r.deliveries : 0;

    /// <summary>True when the shift has a result saved.</summary>
    public bool Has(string id) => id != null && _records.ContainsKey(id);

    /// <summary>Every id in the save, known to the game or not.</summary>
    public IEnumerable<string> Ids => _records.Keys;

    /// <summary>Keeps the better of this result and the saved one, separately for stars and deliveries.</summary>
    public RecordResult Record(string id, int stars, int deliveries)
    {
        if (string.IsNullOrEmpty(id)) return default;
        if (!_records.TryGetValue(id, out ShiftRecord r)) _records[id] = r = new ShiftRecord { id = id };
        RecordResult result = new RecordResult { BetterStars = stars > r.stars, MoreDeliveries = deliveries > r.deliveries };
        if (result.BetterStars) r.stars = stars;
        if (result.MoreDeliveries) r.deliveries = deliveries;
        return result;
    }

    /// <summary>A copy, to compare what a result opened.</summary>
    public TourProgress Clone()
    {
        TourProgress copy = new TourProgress { SeenHowTo = SeenHowTo };
        foreach (ShiftRecord r in _records.Values) copy._records[r.id] = new ShiftRecord { id = r.id, stars = r.stars, deliveries = r.deliveries };
        return copy;
    }

    /// <summary>The save file's text.</summary>
    public string ToJson()
    {
        SaveData data = new SaveData { version = Version, seenHowTo = SeenHowTo, shifts = new List<ShiftRecord>(_records.Values) };
        data.shifts.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
        return JsonUtility.ToJson(data, true);
    }

    /// <summary>
    /// Reads a save file's text. False when it is not a save (not JSON, no version, no list of shifts). Entries without an
    /// id are skipped, negative numbers read as 0, and a repeated id keeps its best numbers.
    /// </summary>
    public static bool TryParse(string json, out TourProgress progress)
    {
        progress = null;
        if (string.IsNullOrWhiteSpace(json)) return false;
        SaveData data;
        try { data = JsonUtility.FromJson<SaveData>(json); }
        catch (Exception) { return false; }
        if (data == null || data.version < 1 || data.shifts == null) return false;
        progress = new TourProgress { SeenHowTo = data.seenHowTo };
        foreach (ShiftRecord r in data.shifts)
            if (r != null && !string.IsNullOrEmpty(r.id)) progress.Record(r.id, Math.Max(0, r.stars), Math.Max(0, r.deliveries));
        return true;
    }
}
