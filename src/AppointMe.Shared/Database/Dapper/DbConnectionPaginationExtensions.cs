using System.Data;
using Dapper;

namespace AppointMe.Shared.Database.Dapper;

public static class DbConnectionPaginationExtensions
{
    extension(IDbConnection connection)
    {
        public async Task<(IEnumerable<T>, int)> QueryWithPaginationAsync<T>(
            string sql,
            object? param,
            CancellationToken cancellationToken
        )
        {
            var totalCount = 0;
            var command = new CommandDefinition(sql, param, cancellationToken: cancellationToken);
            var result = await connection.QueryAsync<T, int, T>(
                command,
                (record, count) =>
                {
                    totalCount = count;
                    return record;
                },
                splitOn: ExtSqlBuilder.TotalCountFieldName
            );
            return (result, totalCount);
        }
    }
}
