using Microsoft.EntityFrameworkCore;

public class AppraisalService
{
    // ---- Appraisal rules: change here if the department's rules change ----
    public const decimal PassingGrade = 3.00m;   // 3.00 or better passes

    private readonly AppDbContext _db;
    public AppraisalService(AppDbContext db) => _db = db;

    private async Task<(List<Subject> Subjects, Dictionary<int, List<int>> Prereqs)> LoadCurriculumAsync()
    {
        var subjects = await _db.Subjects
            .OrderBy(s => s.YearLevel).ThenBy(s => s.Semester).ThenBy(s => s.Id)
            .ToListAsync();
        var prereqs = (await _db.Prerequisites.ToListAsync())
            .GroupBy(p => p.SubjectId)
            .ToDictionary(g => g.Key, g => g.Select(p => p.PrerequisiteSubjectId).ToList());
        return (subjects, prereqs);
    }

    public async Task<List<AppraisalResult>> AppraiseAllAsync()
    {
        var (subjects, prereqs) = await LoadCurriculumAsync();
        var students = await _db.Students.OrderBy(s => s.FullName).ToListAsync();
        var grades = (await _db.GradeRecords.ToListAsync()).ToLookup(g => g.StudentId);
        return students.Select(s => Appraise(s, subjects, prereqs, grades[s.Id].ToList())).ToList();
    }

    public async Task<AppraisalResult?> AppraiseAsync(int studentId)
    {
        var student = await _db.Students.FindAsync(studentId);
        if (student == null) return null;
        var (subjects, prereqs) = await LoadCurriculumAsync();
        var grades = await _db.GradeRecords.Where(g => g.StudentId == studentId).ToListAsync();
        return Appraise(student, subjects, prereqs, grades);
    }

    // appraises everyone and saves Regular / Irregular on each student
    public async Task RunAndSaveAsync()
    {
        foreach (var r in await AppraiseAllAsync())
            r.Student.Status = r.StatusText;
        await _db.SaveChangesAsync();
    }
        // re-appraises one student and saves Regular / Irregular on the student
    public async Task UpdateStatusAsync(int studentId)
    {
        var result = await AppraiseAsync(studentId);
        if (result == null) return;
        result.Student.Status = result.StatusText;
        await _db.SaveChangesAsync();
    }

    // ---------------- the appraisal itself ----------------
    private static SubjectState Classify(string? grade)
    {
        if (string.IsNullOrWhiteSpace(grade)) return SubjectState.NoGrade;
        var value = GradeMath.Value(grade);
        if (value == null) return SubjectState.Incomplete;        // INC, DRP, ...
        return value <= PassingGrade ? SubjectState.Passed : SubjectState.Failed;
    }

    // a retake that passed counts as passed; otherwise incomplete, then no grade, then failed
    private static (SubjectState State, string Grade) Best(IEnumerable<GradeRecord> records)
    {
        var list = records.Select(r => (State: Classify(r.Grade), r.Grade)).ToList();

        var passed = list.Where(x => x.State == SubjectState.Passed)
                         .OrderBy(x => GradeMath.Value(x.Grade)).FirstOrDefault();
        if (passed.Grade != null) return passed;

        foreach (var s in new[] { SubjectState.Incomplete, SubjectState.NoGrade, SubjectState.Failed })
        {
            var hit = list.FirstOrDefault(x => x.State == s);
            if (hit.Grade != null) return hit;
        }
        return (SubjectState.NotTaken, "");
    }

    private static AppraisalResult Appraise(
        Student student, List<Subject> subjects,
        Dictionary<int, List<int>> prereqs, List<GradeRecord> grades)
    {
        var state = grades
            .Where(g => g.MatchedSubjectId != null)
            .GroupBy(g => g.MatchedSubjectId!.Value)
            .ToDictionary(g => g.Key, g => Best(g));

        var passedIds = state.Where(kv => kv.Value.State == SubjectState.Passed)
                             .Select(kv => kv.Key).ToHashSet();
        var byId = subjects.ToDictionary(s => s.Id);

        var all = subjects.Select(s =>
        {
            var st = state.TryGetValue(s.Id, out var v) ? v : (SubjectState.NotTaken, "");
            var missing = prereqs.TryGetValue(s.Id, out var ids)
                ? ids.Where(id => !passedIds.Contains(id)).Select(id => byId[id]).ToList()
                : new List<Subject>();
            return new SubjectStatus { Subject = s, State = st.Item1, Grade = st.Item2, MissingPrereqs = missing };
        }).ToList();

        static int Term(Subject s) => s.YearLevel * 10 + s.Semester;

        var taken = all.Where(s => s.State != SubjectState.NotTaken).ToList();
        int pos = taken.Count == 0 ? 0 : taken.Max(s => Term(s.Subject));

        var result = new AppraisalResult
        {
            Student = student,
            HasGrades = pos > 0,
            PositionYear = pos / 10,
            PositionSemester = pos % 10,
            All = all,
            TotalUnits = subjects.Sum(s => s.Units),
            PassedUnits = all.Where(s => s.State == SubjectState.Passed).Sum(s => s.Subject.Units),
            Backlogs = all.Where(s => Term(s.Subject) <= pos && s.State != SubjectState.Passed).ToList()
        };
        result.Regular = result.HasGrades && result.Backlogs.Count == 0;

        // the term after the student's current position
        int next = pos == 0 ? 11 : (pos % 10 == 1 ? pos + 1 : (pos / 10 + 1) * 10 + 1);
        result.NextTerm = all.Where(s => Term(s.Subject) == next).ToList();

        foreach (var s in all.Where(s => s.State == SubjectState.Passed && s.MissingPrereqs.Count > 0))
        {
            var codes = string.Join(", ", s.MissingPrereqs.Select(p => p.Code));
            result.Warnings.Add($"{s.Subject.Code} has a grade, but its prerequisite ({codes}) is not passed.");
        }

        return result;
    }
}