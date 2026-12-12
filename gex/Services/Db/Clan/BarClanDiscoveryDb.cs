using gex.Common.Code.ExtensionMethods;
using gex.Common.Services.Db;
using gex.Models.Clan;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Services.Db.Clan {

    public class BarClanDiscoveryDb {

        private readonly ILogger<BarClanDiscoveryDb> _Logger;
        private readonly IDbHelper _DbHelper;

        public BarClanDiscoveryDb(ILogger<BarClanDiscoveryDb> logger,
            IDbHelper dbHelper) {

            _Logger = logger;
            _DbHelper = dbHelper;
        }

        public async Task<List<BarClanDiscoveryEntry>> GetEntries(CancellationToken cancel) {
            using DbConnection conn = _DbHelper.Connection(Dbs.MAIN);

            return await conn.QueryListAsync<BarClanDiscoveryEntry>(@"
                WITH player_clans AS (
                    SELECT
                        (regexp_match(user_name, '\[(..+?)\].+'))[1] ""tag"",
                        'bracket' ""type"",
                        user_name,
                        user_id
                    FROM bar_match_player
                    UNION
                    SELECT
                        (regexp_match(user_name, '(..+?)_.+'))[1] ""tag"",
                        'underscore' ""type"",
                        user_name,
                        user_id
                    FROM bar_match_player
                    WHERE user_name NOT LIKE '[%'
                )
                SELECT * FROM player_clans WHERE tag <> '' AND tag IS NOT NULL;",
                cancellationToken: cancel
            );
        }

    }
}
