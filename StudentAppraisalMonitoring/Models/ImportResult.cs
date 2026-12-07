namespace StudentAppraisalMonitoring.Models;

public class ImportResult
{
    public string Title { get; set; } = "";
    public int Added { get; set; }
    public int Updated { get; set; }
    public int Skipped { get; set; }
    public int StudentsCreated { get; set; }
    public List<string> Notes { get; } = new();
    public List<string> Warnings { get; } = new();
}