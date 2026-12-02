using gex.Common.Services.Db;
using System.Data.Common;
using System.Threading.Tasks;

namespace gex.Services.Db.Patches {

    [Patch]
    public class Patch77AddIgnoredWidgetHash : IDbPatch {
        public int MinVersion => 77;
        public string Name => "add bar_widget_ignored_hash";

        public async Task Execute(IDbHelper helper) {
            using DbConnection conn = helper.Connection(Dbs.MAIN);
            using DbCommand cmd = await helper.Command(conn, @"
                CREATE TABLE IF NOT EXISTS bar_widget_ignored_hash (
                    hash varchar NOT NULL PRIMARY KEY,
                    note varchar NOT NULL,
                    timestamp timestamptz NOT NULL DEFAULT (NOW() at time zone 'utc')
                );
            ");

            await cmd.ExecuteNonQueryAsync();
            await conn.CloseAsync();
        }

    }
}
