using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Idempotency;

public static class DbUpdateExceptionExtensions
{
    // Postgres reports a duplicate primary key as SQLSTATE 23505, which Npgsql names UniqueViolation.
    public static bool IsUniqueViolation(this DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
