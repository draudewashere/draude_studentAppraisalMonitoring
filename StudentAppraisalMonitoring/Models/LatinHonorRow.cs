public class LatinHonorRow
{
    public Student Student { get; set; } = null!;
    public decimal Gwa { get; set; }            // rounded to 2 decimals
    public string Tier { get; set; } = "";      // "" when the GWA is above 1.75
    public int PassedUnits { get; set; }
    public int TotalUnits { get; set; }
    public bool Completed { get; set; }         // every curriculum subject passed
    public bool CleanRecord { get; set; }       // no failed, incomplete or blank grade
    public bool Qualified => Tier != "" && Completed && CleanRecord;

    public string WhyNot
    {
        get
        {
            var reasons = new List<string>();
            if (!Completed) reasons.Add($"{TotalUnits - PassedUnits} units remaining");
            if (!CleanRecord) reasons.Add("has a failed, incomplete or blank grade");
            return string.Join(", ", reasons);
        }
    }
}