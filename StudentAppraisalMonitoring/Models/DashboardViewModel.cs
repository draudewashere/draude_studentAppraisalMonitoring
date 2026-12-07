public class DashPerson
{
    public int StudentId { get; set; }
    public string Name { get; set; } = "";
    public string Detail { get; set; } = "";
    public decimal? Gwa { get; set; }
}

public class DashboardViewModel
{
    public int Students { get; set; }
    public int Subjects { get; set; }
    public int Regular { get; set; }
    public int Irregular { get; set; }
    public int Unclassified { get; set; }
    public int[] ByYear { get; set; } = new int[5];      // 1 to 4 = year level, 0 = not set

    public string DeansTerm { get; set; } = "";
    public int DeansQualified { get; set; }
    public int DeansReview { get; set; }
    public List<DashPerson> DeansTop { get; set; } = new();

    public int Summa { get; set; }
    public int Magna { get; set; }
    public int CumLaude { get; set; }
    public int HonorsQualified { get; set; }
    public List<DashPerson> HonorsTop { get; set; } = new();

    public List<DashPerson> Attention { get; set; } = new();
    public int WarningCount { get; set; }

    public int NoId { get; set; }
    public int NoEmail { get; set; }
    public int NoPhone { get; set; }
}