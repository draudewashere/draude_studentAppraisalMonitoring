public class DeansListRow
{
    public Student Student { get; set; } = null!;
    public decimal Gwa { get; set; }
    public int Units { get; set; }
    public string Issues { get; set; } = "";
    public bool Qualified => Issues == "";
}

public class DeansListViewModel
{
    public List<(string SchoolYear, int Semester)> Terms { get; set; } = new();
    public string SchoolYear { get; set; } = "";
    public int Semester { get; set; }
    public List<DeansListRow> Rows { get; set; } = new();
}