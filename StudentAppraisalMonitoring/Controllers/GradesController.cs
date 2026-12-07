using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace StudentAppraisalMonitoring.Controllers;

public class GradesController : Controller
{
    private readonly AppDbContext _db;
    private readonly AppraisalService _appraisal;

    public GradesController(AppDbContext db, AppraisalService appraisal)
    {
        _db = db;
        _appraisal = appraisal;
    }

    // checks the fields shared by the add and edit forms
    private async Task ValidateAsync(GradeFormViewModel m, int? ignoreId)
    {
        m.SchoolYear = (m.SchoolYear ?? "").Trim();
        m.Grade = (m.Grade ?? "").Trim().ToUpperInvariant();

        if (!Regex.IsMatch(m.SchoolYear, @"^\d{4}-\d{4}$"))
            ModelState.AddModelError(nameof(m.SchoolYear), "Use the format 2023-2024.");
        if (m.Semester is < 1 or > 2)
            ModelState.AddModelError(nameof(m.Semester), "Choose the first or second semester.");
        if (!GradeMath.IsValid(m.Grade))
            ModelState.AddModelError(nameof(m.Grade), "Enter a grade from 1.00 to 5.00, or INC, DRP, NG, UD or W.");

        if (ModelState.IsValid && await _db.GradeRecords.AnyAsync(g =>
                g.Id != ignoreId && g.StudentId == m.StudentId && g.MatchedSubjectId == m.SubjectId &&
                g.SchoolYear == m.SchoolYear && g.Semester == m.Semester))
        {
            ModelState.AddModelError("", "This student already has a grade for that subject in that term. Edit that one instead.");
        }
    }

    private async Task FillSubjectsAsync(GradeFormViewModel m)
    {
        var subjects = await _db.Subjects
            .OrderBy(s => s.YearLevel).ThenBy(s => s.Semester).ThenBy(s => s.Id)
            .ToListAsync();
        m.Subjects = subjects
            .Select(s => new SelectListItem($"{s.Code} - {s.Description}", s.Id.ToString()))
            .ToList();
    }

    // ---------------- add ----------------
    public async Task<IActionResult> Create(int studentId, int subjectId = 0)
    {
        var student = await _db.Students.FindAsync(studentId);
        if (student == null) return NotFound();

        var model = new GradeFormViewModel
        {
            StudentId = studentId,
            StudentName = student.FullName,
            SubjectId = subjectId
        };
        await FillSubjectsAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(GradeFormViewModel model)
    {
        var student = await _db.Students.FindAsync(model.StudentId);
        if (student == null) return NotFound();
        model.StudentName = student.FullName;

        var subject = await _db.Subjects.FindAsync(model.SubjectId);
        if (subject == null) ModelState.AddModelError(nameof(model.SubjectId), "Choose a subject.");

        await ValidateAsync(model, null);
        if (!ModelState.IsValid)
        {
            await FillSubjectsAsync(model);
            return View(model);
        }

        _db.GradeRecords.Add(new GradeRecord
        {
            StudentId = student.Id,
            MatchedSubjectId = subject!.Id,
            SubjectCode = subject.Code,
            SubjectDescription = subject.Description,
            SchoolYear = model.SchoolYear!,
            Semester = model.Semester,
            Grade = model.Grade!
        });
        if (student.YearLevel < subject.YearLevel) student.YearLevel = subject.YearLevel;

        await _db.SaveChangesAsync();
        await _appraisal.UpdateStatusAsync(student.Id);
        return RedirectToAction("Details", "Students", new { id = student.Id });
    }

    // ---------------- edit ----------------
    public async Task<IActionResult> Edit(int id)
    {
        var rec = await _db.GradeRecords.Include(g => g.Student).FirstOrDefaultAsync(g => g.Id == id);
        if (rec == null) return NotFound();

        return View(new GradeFormViewModel
        {
            Id = rec.Id,
            StudentId = rec.StudentId,
            StudentName = rec.Student.FullName,
            SubjectId = rec.MatchedSubjectId ?? 0,
            SubjectLabel = $"{rec.SubjectCode} - {rec.SubjectDescription}",
            SchoolYear = rec.SchoolYear,
            Semester = rec.Semester,
            Grade = rec.Grade
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(GradeFormViewModel model)
    {
        var rec = await _db.GradeRecords.Include(g => g.Student).FirstOrDefaultAsync(g => g.Id == model.Id);
        if (rec == null) return NotFound();

        // the student and subject cannot be changed here
        model.StudentId = rec.StudentId;
        model.SubjectId = rec.MatchedSubjectId ?? 0;
        model.StudentName = rec.Student.FullName;
        model.SubjectLabel = $"{rec.SubjectCode} - {rec.SubjectDescription}";

        await ValidateAsync(model, rec.Id);
        if (!ModelState.IsValid) return View(model);

        rec.Grade = model.Grade!;
        rec.SchoolYear = model.SchoolYear!;
        rec.Semester = model.Semester;
        await _db.SaveChangesAsync();
        await _appraisal.UpdateStatusAsync(rec.StudentId);
        return RedirectToAction("Details", "Students", new { id = rec.StudentId });
    }

    // ---------------- delete ----------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var rec = await _db.GradeRecords.FindAsync(id);
        if (rec == null) return NotFound();

        var studentId = rec.StudentId;
        _db.GradeRecords.Remove(rec);
        await _db.SaveChangesAsync();
        await _appraisal.UpdateStatusAsync(studentId);
        return RedirectToAction("Details", "Students", new { id = studentId });
    }
}