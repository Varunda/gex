using gex.Common.Code.ExtensionMethods;
using gex.Common.Services.Db;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Common.Services.Db.Match {

    public class MatchTableColumnUniqueKeysDb {

        private readonly ILogger<MatchTableColumnUniqueKeysDb> _Logger;
        private readonly IDbHelper _DbHelper;

        public MatchTableColumnUniqueKeysDb(ILogger<MatchTableColumnUniqueKeysDb> logger,
            IDbHelper dbHelper) {

            _Logger = logger;
            _DbHelper = dbHelper;
        }

        /// <summary>
        ///     get all the unique keys used in a jsonb column
        /// </summary>
        /// <param name="column">name of the column</param>
        /// <param name="cancel">cancellation token</param>
        /// <returns>a list of keys in a jsonb column</returns>
        public async Task<List<string>> GetJsonbUniqueKeys(string column, CancellationToken cancel) {
            if (column != "game_settings" && column != "host_settings" && column != "spads_settings" && column != "map_settings") {
                throw new InvalidOperationException($"can only get the unique keys of a settings field");
            }

            using DbConnection conn = _DbHelper.Connection(Dbs.MAIN);
            return await conn.QueryListAsync<string>(
                // !!! DANGER !!!
                // SQL INJECTION: the values of column are hard checked above. careful adding new values
                // !!! DANGER !!!
                $"SELECT distinct(jsonb_object_keys({column})) FROM bar_match",
                timeout: 60,
                cancellationToken: cancel
            );
        }

    }
}
