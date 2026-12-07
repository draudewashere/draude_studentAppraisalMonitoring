using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace StudentAppraisalMonitoring.Controllers;

public class LatinHonorsController : Controller
{
    // ---- Latin honors rules: change these if the department's rules change ----
    private const decimal SummaMax = 1.25m;   // 1.00 - 1.25
    private const decimal MagnaMax = 1.50m;   // 1.26 - 1.50
    private const decimal CumMax = 1.75m;     // 1.51 - 1.75

    private readonly AppDbContext _db;
    private readonly AppraisalService _appraisal;

    public LatinHonorsController(AppDbContext db, AppraisalService appraisal)
    {
        _db = db;
        _appraisal = appraisal;
    }

    private static string Tier(decimal gwa) =>
        gwa <= SummaMax ? "Summa Cum Laude" :
        gwa <= MagnaMax ? "Magna Cum Laude" :
        gwa <= CumMax ? "Cum Laude" : "";

    public async Task<IActionResult> Index()
    {
        var results = await _appraisal.AppraiseAllAsync();
        var grades = (await _db.GradeRecords.Include(g => g.MatchedSubject).ToListAsync())
            .ToLookup(g => g.StudentId);

        var rows = new List<LatinHonorRow>();
        foreach (var r in results)
        {
            var mine = grades[r.Student.Id].ToList();
            var exact = GradeMath.GwaExact(mine, out _);
            if (exact == null) continue;

            var gwa = Math.Round(exact.Value, 2, MidpointRounding.AwayFromZero);
            rows.Add(new LatinHonorRow
            {
                Student = r.Student,
                Gwa = gwa,
                Tier = Tier(gwa),
                PassedUnits = r.PassedUnits,
                TotalUnits = r.TotalUnits,
                Completed = r.All.All(s => s.State == SubjectState.Passed),
                CleanRecord = mine.All(g => GradeMath.Value(g.Grade) is decimal v && v <= AppraisalService.PassingGrade)
            });
        }

        return View(rows.OrderBy(r => r.Gwa).ToList());
    }
}