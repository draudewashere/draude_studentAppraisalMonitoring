using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

public class GradeFormViewModel
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public string? StudentName { get; set; }
    public int SubjectId { get; set; }
    public string? SubjectLabel { get; set; }
    public string? SchoolYear { get; set; }
    public int Semester { get; set; } = 1;
    public string? Grade { get; set; }

    [ValidateNever]
    public List<SelectListItem> Subjects { get; set; } = new();
}