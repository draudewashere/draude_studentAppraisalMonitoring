public static class HonorsRules
{
    public const decimal DeansListMaxGwa = 1.75m;   // Dean's List: GWA of 1.75 or better
    public const decimal FailingAbove = 3.00m;      // a grade above this counts as failed
    public const decimal SummaMax = 1.25m;          // 1.00 - 1.25
    public const decimal MagnaMax = 1.50m;          // 1.26 - 1.50
    public const decimal CumMax = 1.75m;            // 1.51 - 1.75

    public static string Tier(decimal gwa) =>
        gwa <= SummaMax ? "Summa Cum Laude" :
        gwa <= MagnaMax ? "Magna Cum Laude" :
        gwa <= CumMax ? "Cum Laude" : "";
}