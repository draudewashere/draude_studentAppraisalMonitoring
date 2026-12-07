using System.Globalization;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentAppraisalMonitoring.Models;

namespace StudentAppraisalMonitoring.Controllers;

public class ImportController : Controller
{
    private readonly AppDbContext _db;
private readonly AppraisalService _appraisal;

public ImportController(AppDbContext db, AppraisalService appraisal)
{
    _db = db;
    _appraisal = appraisal;
}
    private static readonly string[] SpecialGrades = { "INC", "DRP", "NG", "UD", "W" };

    private static readonly Regex NameLabel =
        new(@"^\s*student['’]?s?\s*name\b\s*[:\-]?\s*(.*)$", RegexOptions.IgnoreCase);
    private static readonly Regex IdLabel =
        new(@"^\s*(?:student\s*(?:no|number|id)|id\s*(?:no|number)?)\b\.?\s*[:\-]?\s*(.*)$", RegexOptions.IgnoreCase);
    private static readonly Regex TermLabel =
        new(@"^\s*(First|Second)\s+Semester\b(.*)$", RegexOptions.IgnoreCase);
    private static readonly Regex YearsPart =
        new(@"(\d{4})\s*[-–]\s*(\d{4})");

    private static string Norm(string? s) => Regex.Replace(s ?? "", @"\s+", "").ToUpperInvariant();
    private static string NameKey(string s) => Regex.Replace(s.ToLowerInvariant(), "[^a-z]", "");

    private static bool IsValidGrade(string g) =>
        SpecialGrades.Contains(g) ||
        (decimal.TryParse(g, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) && v >= 1m && v <= 5m);

    // text of a cell; numbers come out like 2.75 or 2 (never 2,75)
    private static string CellText(IXLCell cell)
    {
        var v = cell.Value;
        if (v.IsBlank) return "";
        if (v.IsNumber) return v.GetNumber().ToString("0.##", CultureInfo.InvariantCulture);
        return cell.GetString().Trim();
    }

    // value of a "Label: value" cell, or the next filled cell to its right
    private static string LabelValue(IXLWorksheet ws, int row, int col, string inline)
    {
        if (!string.IsNullOrWhiteSpace(inline)) return inline.Trim();
        for (int c = col + 1; c <= 7; c++)
        {
            var t = CellText(ws.Cell(row, c));
            if (t != "") return t;
        }
        return "";
    }

    public IActionResult Index() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Grades(List<IFormFile>? files)
    {
        var result = new ImportResult { Title = "Grade sheet import" };
        if (files == null || files.Count == 0 || files.All(f => f.Length == 0))
        {
            result.Warnings.Add("No file was selected.");
            return View("Result", result);
        }

        var byCode = (await _db.Subjects.ToListAsync()).ToDictionary(s => Norm(s.Code));
        var allStudents = await _db.Students.ToListAsync();
        var byNumber = allStudents.GroupBy(s => s.StudentNumber).ToDictionary(g => g.Key, g => g.First());
        var byName = allStudents.GroupBy(s => NameKey(s.FullName)).ToDictionary(g => g.Key, g => g.First());
        int placeholder = allStudents.Select(s => s.StudentNumber)
            .Where(n => n.StartsWith("NO-ID-"))
            .Select(n => int.TryParse(n[6..], out var k) ? k : 0)
            .DefaultIfEmpty(0).Max();

        async Task ImportSheet(IXLWorksheet ws, string where)
        {
            int lastRow = Math.Min(ws.LastRowUsed()?.RowNumber() ?? 0, 400);
            if (lastRow == 0) return;

            // 1. student name and number, from the top of the sheet
            string name = "", number = "";
            for (int r = 1; r <= Math.Min(lastRow, 14); r++)
            {
                for (int c = 1; c <= 7; c++)
                {
                    var text = ws.Cell(r, c).GetString().Trim();
                    if (text == "") continue;

                    var m = NameLabel.Match(text);
                    if (m.Success && name == "") { name = LabelValue(ws, r, c, m.Groups[1].Value); continue; }

                    m = IdLabel.Match(text);
                    if (m.Success && number == "") number = LabelValue(ws, r, c, m.Groups[1].Value);
                }
            }
            if (name == "")
            {
                result.Warnings.Add($"{where}: no \"Student's Name:\" found at the top of the sheet. Skipped.");
                result.Skipped++;
                return;
            }

            // 2. find or create the student
            var key = NameKey(name);
            Student? student = null;
            if (number != "" && byNumber.TryGetValue(number, out var byNum)) student = byNum;
            else if (byName.TryGetValue(key, out var byNm)) student = byNm;

            if (student == null)
            {
                if (number == "")
                {
                    number = $"NO-ID-{++placeholder}";
                    result.Warnings.Add($"{where}: no student number found for {name}. Saved as {number}. Add the real number to the sheet and import it again.");
                }
                student = new Student { StudentNumber = number, FullName = name };
                _db.Students.Add(student);
                await _db.SaveChangesAsync();          // gives the new student an Id
                byNumber[number] = student;
                byName[key] = student;
                result.StudentsCreated++;
            }
            else if (number != "" && student.StudentNumber != number)
            {
                if (student.StudentNumber.StartsWith("NO-ID-"))
                {
                    byNumber.Remove(student.StudentNumber);
                    student.StudentNumber = number;
                    byNumber[number] = student;
                    result.Notes.Add($"{name}: student number set to {number}.");
                }
                else
                {
                    result.Warnings.Add($"{where}: {name} already exists with number {student.StudentNumber}, but this sheet says {number}. Skipped.");
                    result.Skipped++;
                    return;
                }
            }

            // 3. read the grades block by block
            string? schoolYear = null;
            int semester = 0, added = 0, updated = 0, maxYear = 0;
            var existing = await _db.GradeRecords.Where(g => g.StudentId == student.Id).ToListAsync();

            for (int r = 1; r <= lastRow; r++)
            {
                // semester heading, e.g. "First Semester 2023 - 2024" (column A or B)
                string heading = "";
                for (int c = 1; c <= 2 && heading == ""; c++)
                {
                    var t = ws.Cell(r, c).GetString().Trim();
                    if (TermLabel.IsMatch(t)) heading = t;
                }
                if (heading != "")
                {
                    semester = TermLabel.Match(heading).Groups[1].Value.StartsWith("F", StringComparison.OrdinalIgnoreCase) ? 1 : 2;
                    var ym = YearsPart.Match(heading);
                    schoolYear = ym.Success ? $"{ym.Groups[1].Value}-{ym.Groups[2].Value}" : null;
                    continue;
                }

                // a subject row has a course number in column A and the units in column C
                var code = ws.Cell(r, 1).GetString().Trim();
                if (code == "" || !int.TryParse(CellText(ws.Cell(r, 3)), out _)) continue;

                // grade in column G; blank means the subject has not been taken yet
                var raw = CellText(ws.Cell(r, 7)).ToUpperInvariant();
                if (raw == "") continue;

                if (!byCode.TryGetValue(Norm(code), out var subject))
                {
                    result.Warnings.Add($"{where}, row {r}: '{code}' is not in the curriculum. Skipped.");
                    continue;
                }
                if (schoolYear == null)
                {
                    result.Warnings.Add($"{where}, row {r}: {subject.Code} has a grade, but its semester has no school year (like 2023 - 2024). Skipped.");
                    continue;
                }
                if (!IsValidGrade(raw))
                {
                    result.Warnings.Add($"{where}, row {r}: '{raw}' is not a valid grade for {subject.Code}. Skipped.");
                    continue;
                }

                var rec = existing.FirstOrDefault(g =>
                    g.MatchedSubjectId == subject.Id && g.SchoolYear == schoolYear && g.Semester == semester);
                if (rec == null)
                {
                    rec = new GradeRecord
                    {
                        StudentId = student.Id,
                        MatchedSubjectId = subject.Id,
                        SchoolYear = schoolYear,
                        Semester = semester
                    };
                    _db.GradeRecords.Add(rec);
                    existing.Add(rec);
                    added++;
                }
                else updated++;

                rec.SubjectCode = subject.Code;
                rec.SubjectDescription = subject.Description;
                rec.Grade = raw;
                maxYear = Math.Max(maxYear, subject.YearLevel);
            }

            if (student.YearLevel < maxYear) student.YearLevel = maxYear;
            await _db.SaveChangesAsync();
                        await _appraisal.UpdateStatusAsync(student.Id);

            result.Added += added;
            result.Updated += updated;
            result.Notes.Add($"{student.FullName} ({student.StudentNumber}): {added} grades added, {updated} updated.");
        }

        foreach (var file in files.Where(f => f.Length > 0))
        {
            if (!file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                result.Warnings.Add($"{file.FileName}: only .xlsx files are supported.");
                result.Skipped++;
                continue;
            }

            XLWorkbook wb;
            try
            {
                using var stream = file.OpenReadStream();
                wb = new XLWorkbook(stream);
            }
            catch
            {
                result.Warnings.Add($"{file.FileName}: the file could not be opened as an Excel workbook.");
                result.Skipped++;
                continue;
            }

            using (wb)
            {
                foreach (var ws in wb.Worksheets)
                    await ImportSheet(ws, $"{file.FileName} / {ws.Name}");
            }
        }

        return View("Result", result);
    }
}