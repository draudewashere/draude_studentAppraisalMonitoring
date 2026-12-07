using System.Globalization;

public static class GradeMath
{
    // numeric value of a grade, or null if it is blank or not a number (INC, DRP, ...)
    public static decimal? Value(string? grade) =>
        decimal.TryParse(grade, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : null;

    // GWA = sum(grade x units) / total units, not rounded
    public static decimal? GwaExact(IEnumerable<GradeRecord> grades, out int units)
    {
        decimal points = 0;
        units = 0;
        foreach (var g in grades)
        {
            if (g.MatchedSubject == null) continue;
            var value = Value(g.Grade);
            if (value == null) continue;
            points += value.Value * g.MatchedSubject.Units;
            units += g.MatchedSubject.Units;
        }
        return units == 0 ? null : points / units;
    }

    // same average rounded to 3 decimals (used by the Dean's List)
    public static decimal? Gwa(IEnumerable<GradeRecord> grades, out int units)
    {
        var exact = GwaExact(grades, out units);
        return exact == null ? null : Math.Round(exact.Value, 3);
    }
        private static readonly string[] SpecialGrades = { "INC", "DRP", "NG", "UD", "W" };

    // a valid grade is 1.00 to 5.00, or one of the special marks
    public static bool IsValid(string? grade)
    {
        if (string.IsNullOrWhiteSpace(grade)) return false;
        var g = grade.Trim().ToUpperInvariant();
        if (SpecialGrades.Contains(g)) return true;
        var v = Value(g);
        return v != null && v >= 1m && v <= 5m;
    }
}