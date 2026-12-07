public static class CurriculumSeeder
{
    private record Row(string Code, string Title, int Units, int Year, int Sem, string Prereqs = "");

    private static readonly Row[] Rows =
    {
        // First Year, First Semester
        new("GE 101", "Understanding the Self/Pag-uunawa sa Sarili", 3, 1, 1),
        new("GE 102", "The Contemporary World/Ang Kasalukuyang Daigdig", 3, 1, 1),
        new("GE 103", "Art Appreciation/Pagpapahalaga sa Sining", 3, 1, 1),
        new("GE 104", "Mathematics in the Modern World/Matematika sa Makabagong Daigdig", 3, 1, 1),
        new("CS 101", "Introduction to Computing", 3, 1, 1),
        new("CS 102", "Program Logic Formulation", 3, 1, 1),
        new("PE 109", "Physical Activities Towards Health & Fitness 1 (PATHFit 1)", 2, 1, 1),
        new("NSTP 101", "ROTC/CWTS/LTS", 3, 1, 1),

        // First Year, Second Semester
        new("GE 106", "Purposive Communication/Malayuning Komunikasyon", 3, 1, 2),
        new("GE 107", "Ethics/Etika", 3, 1, 2),
        new("GE 108", "Science and Technology and Society/Agham Teknolohiya at Lipunan", 3, 1, 2),
        new("GEE 102", "Gender and Society", 3, 1, 2),
        new("CS 103", "Computer Programming 1", 3, 1, 2, "CS 101, CS 102, GE 104"),
        new("PE 110", "Physical Activities Towards Health & Fitness 2 (PATHFit 2): Exercise-based Fitness Activities", 2, 1, 2),
        new("NSTP 102", "ROTC/CWTS/LTS", 3, 1, 2),

        // Second Year, First Semester
        new("GE 109", "Readings in the Philippine History/Mga Babasahin Hinggil sa Kasaysayan ng Pilipinas", 3, 2, 1),
        new("GEE 103", "Living in the IT Era", 3, 2, 1),
        new("GEE 109", "The Entrepreneurial Mind", 3, 2, 1),
        new("CS 104", "Computer Programming 2", 3, 2, 1, "CS 103"),
        new("CS 105", "Data Structures and Algorithms", 3, 2, 1, "CS 103"),
        new("CS 106", "Software Engineering 1", 3, 2, 1, "CS 103"),
        new("PE 111", "Physical Activities Towards Health and Fitness 3 (PATHFit 3)", 2, 2, 1),

        // Second Year, Second Semester
        new("GEM 101", "Life and Works of Rizal/Ang Buhay at mga Akda ni Rizal", 3, 2, 2),
        new("CS 107", "Applications Development & Emerging Technologies", 3, 2, 2, "CS 101, CS 104"),
        new("CS 108", "Information Management", 3, 2, 2, "CS 101, CS 104"),
        new("CS 109", "Discrete Structures 1", 3, 2, 2, "GE 104"),
        new("CS 110", "Object Oriented Programming", 3, 2, 2, "CS 104"),
        new("CS 111", "Software Engineering 2", 3, 2, 2, "CS 106"),
        new("PE 112", "Physical Activities Towards Health and Fitness 4 (PATHFit 4)", 2, 2, 2),

        // Third Year, First Semester
        new("Stat 311", "Basic Statistics", 3, 3, 1, "GE 104"),
        new("CS 112", "Algorithms and Complexity", 3, 3, 1, "CS 103, CS 105"),
        new("CS 113", "Discrete Structures 2", 3, 3, 1, "CS 109"),
        new("CS 114", "Networks and Communication", 3, 3, 1, "CS 101"),
        new("CS 115", "Logic Design and Digital Computer Circuit", 3, 3, 1, "GE 104"),
        new("Free Elective 101", "Technical Writing", 3, 3, 1),
        new("CS Elective 101", "Intelligent System", 3, 3, 1, "CS 104, CS 105"),

        // Third Year, Second Semester
        new("CS 116", "Design and Implementation of Programming Languages", 3, 3, 2, "CS 104"),
        new("CS 117", "Computer Architecture & Assembly Programming", 3, 3, 2, "CS 104, CS 115"),
        new("CS 118", "Thesis 1", 3, 3, 2, "CS 111"),
        new("CS 119", "Information Assurance and Security", 3, 3, 2, "CS 108"),
        new("CS 120", "Business Analytics", 3, 3, 2, "Stat 311"),
        new("Seminar 301", "Computer Seminar", 3, 3, 2),
        new("Free Elective 102", "Mobile Programming", 3, 3, 2),
        new("CS Elective 102", "Graphics and Visual Computing", 3, 3, 2, "CS 104, CS 105, CS 113"),

        // Fourth Year, First Semester
        new("CS 121", "Principles of Operating Systems", 3, 4, 1, "CS 116, CS 117"),
        new("CS 122", "Thesis 2", 3, 4, 1, "CS 118"),
        new("CS 123", "Human-Computer Interaction", 3, 4, 1, "CS 101, CS 116"),
        new("Free Elective 103", "Microcontroller Programming", 3, 4, 1),
        new("CS Elective 103", "Parallel and Distributed Computing", 3, 4, 1, "CS 105, CS 114, CS 117"),

        // Fourth Year, Second Semester
        new("CS 124", "Automata and Language Theory", 3, 4, 2, "CS 105, CS 113"),
        new("OJT", "On-The-Job Training (200 hours)", 3, 4, 2),
        new("Free Elective 104", "Computer System Servicing/Technopreneurship", 3, 4, 2),
    };

    public static void Seed(AppDbContext db)
    {
        if (db.Subjects.Any()) return;   // only seeds an empty curriculum

        var subjects = Rows.Select(r => new Subject
        {
            Code = r.Code, Description = r.Title, Units = r.Units,
            YearLevel = r.Year, Semester = r.Sem
        }).ToList();
        db.Subjects.AddRange(subjects);
        db.SaveChanges();

        var byCode = subjects.ToDictionary(s => s.Code);
        foreach (var r in Rows.Where(r => r.Prereqs != ""))
        {
            var codes = r.Prereqs.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            foreach (var code in codes)
            {
                db.Prerequisites.Add(new Prerequisite
                {
                    SubjectId = byCode[r.Code].Id,
                    PrerequisiteSubjectId = byCode[code].Id
                });
            }
        }
        db.SaveChanges();
    }
}