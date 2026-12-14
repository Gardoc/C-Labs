namespace Truant.Contracts.Teacher;

public sealed class InitializeTeacherRequest
{
    public long SemesterId { get; set; }
    public long RandomSeed { get; set; }
}
