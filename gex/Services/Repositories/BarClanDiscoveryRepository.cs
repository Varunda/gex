using gex.Models.Clan;
using gex.Services.Db.Clan;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Services.Repositories {

    public class BarClanDiscoveryRepository {

        private readonly ILogger<BarClanDiscoveryRepository> _Logger;
        private readonly BarClanDiscoveryDb _Db;

        private readonly IMemoryCache _Cache;

        private const string CACHE_KEY_ALL = "Gex.ClanDiscovery.All";

        public BarClanDiscoveryRepository(ILogger<BarClanDiscoveryRepository> logger,
            BarClanDiscoveryDb db, IMemoryCache cache) {

            _Logger = logger;
            _Db = db;
            _Cache = cache;
        }

        public async Task<List<BarClanDiscoveryEntry>> GetEntries(CancellationToken cancel) {
            if (_Cache.TryGetValue(CACHE_KEY_ALL, out List<BarClanDiscoveryEntry>? discs) == false || discs == null) {
                discs = await _Db.GetEntries(cancel);

                _Cache.Set(CACHE_KEY_ALL, discs, new MemoryCacheEntryOptions() {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1)
                });
            }

            return discs;
        }

    }
}
