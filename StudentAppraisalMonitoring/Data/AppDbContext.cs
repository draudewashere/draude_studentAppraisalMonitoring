using Microsoft.EntityFrameworkCore;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Prerequisite> Prerequisites => Set<Prerequisite>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<GradeRecord> GradeRecords => Set<GradeRecord>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Prerequisite>()
            .HasOne(p => p.Subject).WithMany().HasForeignKey(p => p.SubjectId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<Prerequisite>()
            .HasOne(p => p.PrerequisiteSubject).WithMany().HasForeignKey(p => p.PrerequisiteSubjectId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}