public enum SubjectState { Passed, Failed, Incomplete, NoGrade, NotTaken }

public class SubjectStatus
{
    public Subject Subject { get; set; } = null!;
    public SubjectState State { get; set; }
    public string Grade { get; set; } = "";
    public List<Subject> MissingPrereqs { get; set; } = new();   // prerequisites not yet passed
    public bool CanEnroll => State != SubjectState.Passed && MissingPrereqs.Count == 0;
}

public class AppraisalResult
{
    public Student Student { get; set; } = null!;
    public bool HasGrades { get; set; }
    public bool Regular { get; set; }
    public int PositionYear { get; set; }       // highest curriculum term with any grade
    public int PositionSemester { get; set; }
    public int PassedUnits { get; set; }
    public int TotalUnits { get; set; }
    public List<SubjectStatus> All { get; set; } = new();        // whole curriculum
    public List<SubjectStatus> Backlogs { get; set; } = new();   // not passed, up to the position
    public List<SubjectStatus> NextTerm { get; set; } = new();   // subjects of the next term
    public List<string> Warnings { get; set; } = new();

    public int RecommendedUnits =>
        Backlogs.Concat(NextTerm).Where(s => s.CanEnroll).Sum(s => s.Subject.Units);

    public string StatusText => !HasGrades ? "Unclassified" : Regular ? "Regular" : "Irregular";

    public string PositionText => !HasGrades ? "No grades yet" :
        $"Year {PositionYear}, {(PositionSemester == 1 ? "1st" : "2nd")} sem";
}