using Npgsql;
using Truant.Teacher.Service.Models;

namespace Truant.Teacher.Service.Data;

public class TeacherRepository
{
    private readonly string connectionString;

    public TeacherRepository(string connectionString)
    {
        this.connectionString = connectionString;
    }

    public async Task SaveSessionAsync(TeacherSession session, CancellationToken cancellationToken = default)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        const string sql = """
            INSERT INTO teacher_sessions (semester_id, subject, rule, subject_a, subject_b, random_state)
            VALUES (@semesterId, @subject, @rule, @subjectA, @subjectB, @randomState)
            ON CONFLICT (semester_id, subject) DO UPDATE SET
                rule = EXCLUDED.rule, subject_a = EXCLUDED.subject_a,
                subject_b = EXCLUDED.subject_b, random_state = EXCLUDED.random_state;
            """;
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("semesterId", session.SemesterId);
        command.Parameters.AddWithValue("subject", session.Subject);
        command.Parameters.AddWithValue("rule", session.Rule);
        command.Parameters.AddWithValue("subjectA", (object?)session.SubjectA ?? DBNull.Value);
        command.Parameters.AddWithValue("subjectB", (object?)session.SubjectB ?? DBNull.Value);
        command.Parameters.AddWithValue("randomState", session.RandomState);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<TeacherSession?> GetSessionAsync(long semesterId, string subject, CancellationToken cancellationToken = default)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        const string sql = "SELECT semester_id, subject, rule, subject_a, subject_b, random_state FROM teacher_sessions WHERE semester_id=@semesterId AND subject=@subject;";
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("semesterId", semesterId);
        command.Parameters.AddWithValue("subject", subject);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return new TeacherSession
        {
            SemesterId = reader.GetInt64(0), Subject = reader.GetString(1), Rule = reader.GetInt32(2),
            SubjectA = reader.IsDBNull(3) ? null : reader.GetString(3),
            SubjectB = reader.IsDBNull(4) ? null : reader.GetString(4), RandomState = reader.GetInt64(5)
        };
    }

    public async Task UpdateRandomStateAsync(long semesterId, string subject, long randomState, CancellationToken cancellationToken = default)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        const string sql = "UPDATE teacher_sessions SET random_state=@randomState WHERE semester_id=@semesterId AND subject=@subject;";
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("semesterId", semesterId);
        command.Parameters.AddWithValue("subject", subject);
        command.Parameters.AddWithValue("randomState", randomState);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<TeacherAnswer?> GetAnswerAsync(long semesterId, int dayNumber, string subject, CancellationToken cancellationToken = default)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        const string sql = "SELECT semester_id, day_number, subject, was_asked FROM teacher_answers WHERE semester_id=@semesterId AND day_number=@dayNumber AND subject=@subject;";
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("semesterId", semesterId);
        command.Parameters.AddWithValue("dayNumber", dayNumber);
        command.Parameters.AddWithValue("subject", subject);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return new TeacherAnswer
        {
            SemesterId = reader.GetInt64(0), DayNumber = reader.GetInt32(1),
            Subject = reader.GetString(2), WasAsked = reader.GetBoolean(3)
        };
    }

    public async Task SaveAnswerAsync(TeacherSession session, int dayNumber, bool wasAsked, CancellationToken cancellationToken = default)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        const string insert = "INSERT INTO teacher_answers (semester_id, day_number, subject, was_asked) VALUES (@semesterId, @dayNumber, @subject, @wasAsked) ON CONFLICT (semester_id, day_number, subject) DO NOTHING;";
        await using (var answerCommand = new NpgsqlCommand(insert, connection, transaction))
        {
            answerCommand.Parameters.AddWithValue("semesterId", session.SemesterId);
            answerCommand.Parameters.AddWithValue("dayNumber", dayNumber);
            answerCommand.Parameters.AddWithValue("subject", session.Subject);
            answerCommand.Parameters.AddWithValue("wasAsked", wasAsked);
            await answerCommand.ExecuteNonQueryAsync(cancellationToken);
        }
        const string update = "UPDATE teacher_sessions SET random_state=@randomState WHERE semester_id=@semesterId AND subject=@subject;";
        await using (var sessionCommand = new NpgsqlCommand(update, connection, transaction))
        {
            sessionCommand.Parameters.AddWithValue("semesterId", session.SemesterId);
            sessionCommand.Parameters.AddWithValue("subject", session.Subject);
            sessionCommand.Parameters.AddWithValue("randomState", session.RandomState);
            await sessionCommand.ExecuteNonQueryAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task SaveConfigurationsAsync(long semesterId, List<TeacherConfiguration> configurations, CancellationToken cancellationToken = default)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        const string sql = """
            INSERT INTO teacher_configurations
            (
                semester_id,
                subject,
                rule,
                subject_a,
                subject_b
            )
            VALUES
            (
                @semesterId,
                @subject,
                @rule,
                @subjectA,
                @subjectB
            )
            ON CONFLICT (semester_id, subject)
            DO UPDATE SET
                rule = EXCLUDED.rule,
                subject_a = EXCLUDED.subject_a,
                subject_b = EXCLUDED.subject_b;
            """;

        try
        {
            foreach (TeacherConfiguration teacher in configurations)
            {
                await using var command = new NpgsqlCommand(sql, connection, transaction);

                command.Parameters.AddWithValue("semesterId", semesterId);
                command.Parameters.AddWithValue("subject", teacher.Subject);
                command.Parameters.AddWithValue("rule", teacher.Rule);
                command.Parameters.AddWithValue("subjectA", (object?)teacher.SubjectA ?? DBNull.Value);
                command.Parameters.AddWithValue("subjectB", (object?)teacher.SubjectB ?? DBNull.Value);

                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<TeacherConfiguration?> GetConfigurationAsync(long semesterId, string subject, CancellationToken cancellationToken = default)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        const string sql = """
            SELECT semester_id, subject, rule, subject_a, subject_b
            FROM teacher_configurations
            WHERE semester_id = @semesterId AND subject = @subject;
            """;

        await using var command = new NpgsqlCommand(sql, connection);

        command.Parameters.AddWithValue("semesterId", semesterId);
        command.Parameters.AddWithValue("subject", subject);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
            return null;

        return new TeacherConfiguration
        {
            SemesterId = reader.GetInt64(0),
            Subject = reader.GetString(1),
            Rule = reader.GetInt32(2),
            SubjectA = reader.IsDBNull(3) ? null : reader.GetString(3),
            SubjectB = reader.IsDBNull(4) ? null : reader.GetString(4)
        };
    }
}
