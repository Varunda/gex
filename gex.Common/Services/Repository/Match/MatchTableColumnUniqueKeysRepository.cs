using gex.Common.Services.Db.Match;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Common.Services.Repository.Match {

    public class MatchTableColumnUniqueKeysRepository {

        private readonly ILogger<MatchTableColumnUniqueKeysRepository> _Logger;
        private readonly MatchTableColumnUniqueKeysDb _Db;
        private readonly IMemoryCache _Cache;

        private const string CACHE_KEY_JSONB_COLUMN_KEYS = "Gex.MatchColumn.UniqueJsonbKeys.{0}"; // {0} => column name

        public MatchTableColumnUniqueKeysRepository(ILogger<MatchTableColumnUniqueKeysRepository> logger,
            MatchTableColumnUniqueKeysDb db, IMemoryCache cache) {

            _Logger = logger;
            _Db = db;
            _Cache = cache;
        }

        public async Task<List<string>> GetJsonbUniqueKeys(string column, CancellationToken cancel) {
            if (column != "game_settings" && column != "host_settings" && column != "spads_settings" && column != "map_settings") {
                throw new InvalidOperationException($"can only get the unique keys of a settings field");
            }

            string cacheKey = string.Format(CACHE_KEY_JSONB_COLUMN_KEYS, column);
            if (_Cache.TryGetValue(cacheKey, out List<string>? keys) == false || keys == null) {
                keys = await _Db.GetJsonbUniqueKeys(column, cancel);

                _Cache.Set(cacheKey, keys, new MemoryCacheEntryOptions() {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
                });
            }

            return keys;
        }

    }
}
