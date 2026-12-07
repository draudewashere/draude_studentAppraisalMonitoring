public class GradeRecord
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public string SubjectCode { get; set; } = "";
    public string SubjectDescription { get; set; } = "";
    public string Grade { get; set; } = "";
    public string SchoolYear { get; set; } = "";
    public int Semester { get; set; }
    public int? MatchedSubjectId { get; set; }
    public Subject? MatchedSubject { get; set; }
}