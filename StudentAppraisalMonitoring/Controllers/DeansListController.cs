using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace StudentAppraisalMonitoring.Controllers;

public class DeansListController : Controller
{
    // ---- Dean's List rules: change these if the department's rules change ----
    private const decimal MaxGwa = 1.75m;        // GWA of 1.75 or better
    private const decimal FailingAbove = 3.00m;  // a grade above this counts as failed

    private readonly AppDbContext _db;
    public DeansListController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? schoolYear, int? semester)
    {
        var terms = await _db.GradeRecords
            .Select(g => new { g.SchoolYear, g.Semester })
            .Distinct()
            .OrderByDescending(t => t.SchoolYear).ThenByDescending(t => t.Semester)
            .ToListAsync();

        var model = new DeansListViewModel
        {
            Terms = terms.Select(t => (t.SchoolYear, t.Semester)).ToList()
        };
        if (terms.Count == 0) return View(model);

        // default to the most recent term
        var chosen = terms.FirstOrDefault(t => t.SchoolYear == schoolYear && t.Semester == semester) ?? terms[0];
        model.SchoolYear = chosen.SchoolYear;
        model.Semester = chosen.Semester;

        var grades = await _db.GradeRecords
            .Include(g => g.MatchedSubject)
            .Include(g => g.Student)
            .Where(g => g.SchoolYear == chosen.SchoolYear && g.Semester == chosen.Semester)
            .ToListAsync();

        foreach (var grp in grades.GroupBy(g => g.StudentId))
        {
            var gwa = GradeMath.Gwa(grp, out var units);
            if (gwa == null || gwa > MaxGwa) continue;

            var issues = new List<string>();
            if (grp.Any(g => string.IsNullOrWhiteSpace(g.Grade))) issues.Add("blank grade");
            if (grp.Any(g => !string.IsNullOrWhiteSpace(g.Grade) && GradeMath.Value(g.Grade) == null)) issues.Add("incomplete or dropped subject");
            if (grp.Any(g => GradeMath.Value(g.Grade) > FailingAbove)) issues.Add("failing grade");

            model.Rows.Add(new DeansListRow
            {
                Student = grp.First().Student,
                Gwa = gwa.Value,
                Units = units,
                Issues = string.Join(", ", issues)
            });
        }

        model.Rows = model.Rows.OrderBy(r => r.Gwa).ToList();
        return View(model);
    }
}