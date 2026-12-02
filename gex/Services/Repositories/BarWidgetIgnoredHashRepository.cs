using gex.Common.Models.Bar;
using gex.Services.Db.Bar;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Services.Repositories {

    public class BarWidgetIgnoredHashRepository {

        private readonly ILogger<BarWidgetIgnoredHashRepository> _Logger;
        private readonly BarWidgetIgnoredHashDb _IgnoredHashDb;

        private const string CACHE_KEY = "Gex.WidgetIgnoredHash.All";
        private readonly IMemoryCache _Cache;

        public BarWidgetIgnoredHashRepository(ILogger<BarWidgetIgnoredHashRepository> logger,
            BarWidgetIgnoredHashDb ignoredHashDb, IMemoryCache cache) {

            _Logger = logger;
            _IgnoredHashDb = ignoredHashDb;
            _Cache = cache;
        }

        public async Task<List<BarWidgetIgnoredHash>> GetAll(CancellationToken cancel) {
            if (_Cache.TryGetValue(CACHE_KEY, out List<BarWidgetIgnoredHash>? all) == false || all == null) {
                all = await _IgnoredHashDb.GetAll(cancel);

                _Cache.Set(CACHE_KEY, all, new MemoryCacheEntryOptions() {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
                });
            }

            return all;
        }

        public Task Insert(BarWidgetIgnoredHash hash, CancellationToken cancel) {
            _Cache.Remove(CACHE_KEY);
            return _IgnoredHashDb.Insert(hash, cancel);
        }

        public Task Delete(string hash, CancellationToken cancel) {
            _Cache.Remove(CACHE_KEY);
            return _IgnoredHashDb.Delete(hash, cancel);
        }

    }
}
