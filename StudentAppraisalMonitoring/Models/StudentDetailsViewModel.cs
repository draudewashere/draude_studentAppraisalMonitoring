public class SemesterBlock
{
    public string SchoolYear { get; set; } = "";
    public int Semester { get; set; }
    public List<GradeRecord> Grades { get; set; } = new();
    public List<SubjectStatus> Missing { get; set; } = new();   // subjects of this term with no grade yet
    public decimal? Gwa { get; set; }
    public int UnitsWithGrade { get; set; }
}

public class StudentDetailsViewModel
{
    public Student Student { get; set; } = null!;
    public List<SemesterBlock> Semesters { get; set; } = new();
    public List<SubjectStatus> LeftOver { get; set; } = new();  // no-grade subjects that fit no semester
    public int NoGradeCount { get; set; }
    public decimal? OverallGwa { get; set; }
}