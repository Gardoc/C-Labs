namespace Truant.Teacher.Service.Models;

public sealed class TeacherAnswer
{
    public long SemesterId { get; set; }
    public int DayNumber { get; set; }
    public string Subject { get; set; } = string.Empty;
    public bool WasAsked { get; set; }
}
