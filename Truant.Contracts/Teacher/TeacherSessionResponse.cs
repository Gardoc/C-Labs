namespace Truant.Contracts.Teacher;

public sealed class TeacherSessionResponse
{
    public long SemesterId { get; set; }
    public string Subject { get; set; } = string.Empty;
}
