using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace StudentAppraisalMonitoring.Controllers;

public class SubjectsController : Controller
{
    private readonly AppDbContext _db;
    public SubjectsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
{
    var subjects = await _db.Subjects
        .OrderBy(s => s.YearLevel).ThenBy(s => s.Semester).ThenBy(s => s.Id)
        .ToListAsync();

    var prereqs = await _db.Prerequisites.Include(p => p.PrerequisiteSubject).ToListAsync();
    ViewBag.Prereqs = prereqs
        .GroupBy(p => p.SubjectId)
        .ToDictionary(g => g.Key, g => string.Join(", ", g.Select(p => p.PrerequisiteSubject.Code)));

    return View(subjects);
}
    public IActionResult Create() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Code,Description,Units,YearLevel,Semester")] Subject subject)
    {
        if (!ModelState.IsValid) return View(subject);
        _db.Add(subject);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}