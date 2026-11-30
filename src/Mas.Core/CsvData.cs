using System.Globalization;

namespace Mas.Core;

public record CsvRows(double[] Arrivals, double[] Service);

// Reads a CSV with an arrival column and a service time column (names may vary slightly).
public static class CsvData
{
    public static CsvRows Parse(string text)
    {
        string[] lines = text.Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length < 2) throw new ArgumentException("The CSV needs a header row and data rows.");
        string[] head = lines[0].Trim('﻿').Split(',').Select(h => h.Trim().Trim('"').ToLowerInvariant().Replace(" ", "")).ToArray();
        int a = Array.FindIndex(head, h => h.StartsWith("arrival"));
        int s = Array.FindIndex(head, h => h.StartsWith("servicetime"));
        if (a < 0 || s < 0) throw new ArgumentException("Columns ArrivalTime and ServiceTime_Min are required.");

        var arrivals = new List<double>();
        var service = new List<double>();
        for (int i = 1; i < lines.Length; i++)
        {
            string[] cell = lines[i].Split(',').Select(x => x.Trim().Trim('"')).ToArray();
            if (cell.All(x => x == "")) continue;
            if (cell.Length <= Math.Max(a, s)) throw new ArgumentException($"Line {i + 1}: missing columns.");
            arrivals.Add(Minutes(cell[a], i + 1));
            if (!TryNumber(cell[s], out double time) || time <= 0)
                throw new ArgumentException($"Line {i + 1}: service time '{cell[s]}' must be a number above 0.");
            service.Add(time);
        }
        if (arrivals.Count == 0) throw new ArgumentException("The CSV has no data rows.");
        Dataset.InterArrivals(arrivals.ToArray());      // checks the order
        return new(arrivals.ToArray(), service.ToArray());
    }

    // Accepts 24-hour HH:MM or plain minutes
    static double Minutes(string text, int line)
    {
        string[] p = text.Split(':');
        if (p.Length == 2 && int.TryParse(p[0], out int h) && int.TryParse(p[1], out int m) && h is >= 0 and < 24 && m is >= 0 and < 60)
            return h * 60 + m;
        if (p.Length == 1 && TryNumber(text, out double value) && value >= 0) return value;
        throw new ArgumentException($"Line {line}: arrival time '{text}' must be HH:MM or minutes.");
    }

    static bool TryNumber(string s, out double v) =>
        double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && double.IsFinite(v);
}
