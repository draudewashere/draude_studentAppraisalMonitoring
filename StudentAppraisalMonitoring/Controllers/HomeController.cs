using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentAppraisalMonitoring.Models;

namespace StudentAppraisalMonitoring.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;
    private readonly AppraisalService _appraisal;

    public HomeController(AppDbContext db, AppraisalService appraisal)
    {
        _db = db;
        _appraisal = appraisal;
    }

    public async Task<IActionResult> Index()
    {
        var results = await _appraisal.AppraiseAllAsync();
        var gradeRows = await _db.GradeRecords.Include(g => g.MatchedSubject).ToListAsync();
        var byStudent = gradeRows.ToLookup(g => g.StudentId);
        var studentById = results.ToDictionary(r => r.Student.Id, r => r.Student);

        var vm = new DashboardViewModel
        {
            Students = results.Count,
            Subjects = await _db.Subjects.CountAsync(),
            Regular = results.Count(r => r.StatusText == "Regular"),
            Irregular = results.Count(r => r.StatusText == "Irregular"),
            Unclassified = results.Count(r => r.StatusText == "Unclassified"),
            WarningCount = results.Count(r => r.Warnings.Any()),
            NoId = results.Count(r => r.Student.StudentNumber.StartsWith("NO-ID-")),
            NoEmail = results.Count(r => string.IsNullOrWhiteSpace(r.Student.Email)),
            NoPhone = results.Count(r => string.IsNullOrWhiteSpace(r.Student.Phone))
        };

        foreach (var r in results)
            vm.ByYear[Math.Clamp(r.Student.YearLevel, 0, 4)]++;

        // needs attention: irregular students, most backlogs first
        vm.Attention = results
            .Where(r => r.StatusText == "Irregular")
            .OrderByDescending(r => r.Backlogs.Count)
            .Take(5)
            .Select(r => new DashPerson
            {
                StudentId = r.Student.Id,
                Name = r.Student.FullName,
                Detail = $"{r.Backlogs.Count} backlog(s)"
            })
            .ToList();

        // Dean's List for the latest term that has grades
        var latest = gradeRows
            .Select(g => new { g.SchoolYear, g.Semester }).Distinct()
            .OrderBy(t => t.SchoolYear).ThenBy(t => t.Semester)
            .LastOrDefault();

        if (latest != null)
        {
            vm.DeansTerm = $"{latest.SchoolYear}, {(latest.Semester == 1 ? "First" : "Second")} Semester";
            var qualified = new List<DashPerson>();

            foreach (var grp in gradeRows
                .Where(g => g.SchoolYear == latest.SchoolYear && g.Semester == latest.Semester)
                .GroupBy(g => g.StudentId))
            {
                var gwa = GradeMath.Gwa(grp, out _);
                if (gwa == null || gwa > HonorsRules.DeansListMaxGwa) continue;

                bool clean = grp.All(g => GradeMath.Value(g.Grade) is decimal v && v <= HonorsRules.FailingAbove);
                if (!clean) { vm.DeansReview++; continue; }

                var student = studentById[grp.Key];
                qualified.Add(new DashPerson { StudentId = student.Id, Name = student.FullName, Gwa = gwa });
            }

            vm.DeansQualified = qualified.Count;
            vm.DeansTop = qualified.OrderBy(p => p.Gwa).Take(5).ToList();
        }

        // Latin honors: overall GWA of all courses, rounded to 2 decimals
        foreach (var r in results)
        {
            var mine = byStudent[r.Student.Id].ToList();
            var exact = GradeMath.GwaExact(mine, out _);
            if (exact == null) continue;

            var gwa = Math.Round(exact.Value, 2, MidpointRounding.AwayFromZero);
            var tier = HonorsRules.Tier(gwa);
            if (tier == "") continue;

            if (tier == "Summa Cum Laude") vm.Summa++;
            else if (tier == "Magna Cum Laude") vm.Magna++;
            else vm.CumLaude++;

            bool completed = r.All.All(s => s.State == SubjectState.Passed);
            bool clean = mine.All(g => GradeMath.Value(g.Grade) is decimal x && x <= AppraisalService.PassingGrade);
            if (completed && clean) vm.HonorsQualified++;

            vm.HonorsTop.Add(new DashPerson
            {
                StudentId = r.Student.Id,
                Name = r.Student.FullName,
                Gwa = gwa,
                Detail = tier
            });
        }
        vm.HonorsTop = vm.HonorsTop.OrderBy(p => p.Gwa).Take(5).ToList();

        return View(vm);
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}