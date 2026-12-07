public class Student
{
    public int Id { get; set; }
    public string StudentNumber { get; set; } = "";
    public string FullName { get; set; } = "";
    public int YearLevel { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public bool IsTransferee { get; set; }
    public bool IsShifter { get; set; }
    public string Status { get; set; } = "Unclassified";
    public List<GradeRecord> Grades { get; set; } = new();
}