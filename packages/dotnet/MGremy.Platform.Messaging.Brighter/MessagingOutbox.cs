using System.Data.Common;
using Npgsql;
using Paramore.Brighter;
using Paramore.Brighter.Outbox.PostgreSql;

namespace MGremy.Platform.Messaging.Brighter;

/// <summary>
///     The PostgreSQL outbox of Brighter, in our schema: Brighter only uses the configured schema to create the table, its
///     queries rely on the search path, which belongs to the application on its own connection.
/// </summary>
internal sealed class MessagingOutbox : PostgreSqlOutbox
{
    public MessagingOutbox(string connectionString)
        : base(Configuration(connectionString))
    {
    }

    /// <summary>The outbox of a host that only knows its DbContext: what Brighter reads by itself uses a similar connection.</summary>
    public MessagingOutbox(NpgsqlConnection connection)
        : base(Configuration(connection.ConnectionString), new SimilarConnectionProvider(connection))
    {
    }

    protected override string GenerateSqlText(string sqlFormat, params string[] orderedParams)
    {
        return string.Format(sqlFormat, [$"\"{MessagingSetup.Schema}\".\"{MessagingSetup.OutboxTable}\"", .. orderedParams]);
    }

    private static RelationalDatabaseConfiguration Configuration(string connectionString)
    {
        return new RelationalDatabaseConfiguration(connectionString, outBoxTableName: MessagingSetup.OutboxTable);
    }

    private sealed class SimilarConnectionProvider : RelationalDbConnectionProvider
    {
        // A clone keeps the password, which the connection string of an opened connection has lost
        private readonly ICloneable _connection;

        public SimilarConnectionProvider(ICloneable connection)
        {
            _connection = (ICloneable)connection.Clone();
        }

        public override DbConnection GetConnection()
        {
            var connection = (DbConnection)_connection.Clone();
            connection.Open();

            return connection;
        }
    }
}
