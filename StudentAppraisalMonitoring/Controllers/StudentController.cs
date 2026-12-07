using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace StudentAppraisalMonitoring.Controllers;

public class StudentsController : Controller
{
    private readonly AppDbContext _db;
    public StudentsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? q)
    {
        var query = _db.Students.AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(s => s.FullName.Contains(q) || s.StudentNumber.Contains(q));
        ViewBag.Query = q;
        return View(await query.OrderBy(s => s.FullName).ToListAsync());
    }

    public IActionResult Create() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("StudentNumber,FullName,Email,Phone,IsTransferee,IsShifter")] Student student)
    {
        if (!ModelState.IsValid) return View(student);
        _db.Add(student);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var s = await _db.Students.FindAsync(id);
        if (s != null) { _db.Students.Remove(s); await _db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id, [FromServices] AppraisalService appraisals)
    {
        var student = await _db.Students.FindAsync(id);
        if (student == null) return NotFound();

        var grades = await _db.GradeRecords
            .Include(g => g.MatchedSubject)
            .Where(g => g.StudentId == id)
            .ToListAsync();

        var appraisal = await appraisals.AppraiseAsync(id);

        // subjects that are due (up to the student's current term) but have no grade:
        // either no record at all (NotTaken) or a record with a blank grade (NoGrade)
        var noGrade = appraisal == null
            ? new List<SubjectStatus>()
            : appraisal.Backlogs
                .Where(s => s.State == SubjectState.NotTaken || s.State == SubjectState.NoGrade)
                .ToList();
        var noRecord = noGrade.Where(s => s.State == SubjectState.NotTaken).ToList();
        var placed = new HashSet<int>();

        var model = new StudentDetailsViewModel { Student = student, NoGradeCount = noGrade.Count };

        foreach (var grp in grades
            .GroupBy(g => new { g.SchoolYear, g.Semester })
            .OrderBy(g => g.Key.SchoolYear).ThenBy(g => g.Key.Semester))
        {
            var block = new SemesterBlock
            {
                SchoolYear = grp.Key.SchoolYear,
                Semester = grp.Key.Semester,
                Grades = grp.OrderBy(g => g.MatchedSubjectId).ToList()
            };
            block.Gwa = GradeMath.Gwa(block.Grades, out var units);
            block.UnitsWithGrade = units;

            // the curriculum term that most of this semester's subjects belong to
            var term = block.Grades
                .Where(g => g.MatchedSubject != null)
                .GroupBy(g => new { Year = g.MatchedSubject!.YearLevel, Sem = g.MatchedSubject.Semester })
                .OrderByDescending(t => t.Count())
                .Select(t => t.Key)
                .FirstOrDefault();

            if (term != null)
            {
                block.Missing = noRecord
                    .Where(s => !placed.Contains(s.Subject.Id)
                             && s.Subject.YearLevel == term.Year && s.Subject.Semester == term.Sem)
                    .ToList();
                foreach (var m in block.Missing) placed.Add(m.Subject.Id);
            }

            model.Semesters.Add(block);
        }

        model.LeftOver = noRecord.Where(s => !placed.Contains(s.Subject.Id)).ToList();
        model.OverallGwa = GradeMath.Gwa(grades, out _);
        return View(model);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var student = await _db.Students.FindAsync(id);
        return student == null ? NotFound() : View(student);
    }

    [HttpPost, ActionName("Edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPost(int id)
    {
        var student = await _db.Students.FindAsync(id);
        if (student == null) return NotFound();

        // only these fields can be changed from the form
        var bound = await TryUpdateModelAsync(student, "",
            s => s.StudentNumber, s => s.FullName, s => s.YearLevel,
            s => s.Email, s => s.Phone, s => s.IsTransferee, s => s.IsShifter);

        if (bound)
        {
            student.StudentNumber = student.StudentNumber.Trim();
            student.FullName = student.FullName.Trim();
            student.Email = string.IsNullOrWhiteSpace(student.Email) ? null : student.Email.Trim();
            student.Phone = string.IsNullOrWhiteSpace(student.Phone) ? null : student.Phone.Trim();

            if (await _db.Students.AnyAsync(s => s.Id != id && s.StudentNumber == student.StudentNumber))
                ModelState.AddModelError(nameof(Student.StudentNumber), "Another student already has this number.");

            if (student.Email != null && !new EmailAddressAttribute().IsValid(student.Email))
                ModelState.AddModelError(nameof(Student.Email), "Enter a valid email address.");

            if (student.YearLevel is < 0 or > 4)
                ModelState.AddModelError(nameof(Student.YearLevel), "Year level must be between 1 and 4.");
        }

        if (!ModelState.IsValid) return View(student);

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id });
    }
}