using System.Data.Common;
using Microsoft.Data.SqlClient;

namespace AppointMe.Shared.Database;

public sealed class SqlConnectionFactory(string connectionString) : IDbConnectionFactory
{
    public async Task<DbConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var sqlConnection = new SqlConnection(connectionString);
        try
        {
            await sqlConnection.OpenAsync(cancellationToken);
        }
        catch
        {
            await sqlConnection.DisposeAsync();
            throw;
        }

        return sqlConnection;
    }
}
