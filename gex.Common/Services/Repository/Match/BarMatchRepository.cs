using gex.Common.Code.Constants;
using gex.Common.Models;
using gex.Common.Models.Map;
using gex.Common.Models.Match;
using gex.Common.Models.Search;
using gex.Common.Services.Db.Match;
using gex.Common.Services.Parser;
using gex.Common.Services.Storage;
using gex.Common.Services.Util;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Common.Services.Repository.Match {

    public class BarMatchRepository {

        private readonly ILogger<BarMatchRepository> _Logger;
        private readonly IBarMatchDb _MatchDb;

        private readonly IMemoryCache _Cache;
        private const string CACHE_KEY_ID = "Gex.Match.ID.{0}"; // {0} => game ID
        private const string CACHE_KEY_OLDEST = "Gex.Match.Oldest";
        private const string CACHE_KEY_UNIQUE_ENGINES = "Gex.Match.Unique.Engines";
        private const string CACHE_KEY_UNIQUE_GAME_VERSIONS = "Gex.Match.Unique.GameVersions";
        private const string CACHE_KEY_GAMES_BY_USER = "Gex.Match.User.{0}"; // {0} => user ID

        public BarMatchRepository(ILogger<BarMatchRepository> logger,
            IBarMatchDb matchDb, IMemoryCache cache) {

            _Logger = logger;
            _MatchDb = matchDb;
            _Cache = cache;
        }

        /// <summary>
        ///     get a specific <see cref="BarMatch"/> by its <see cref="BarMatch.ID"/>
        /// </summary>
        /// <param name="gameID">ID of the match to get</param>
        /// <param name="cancel">cancellation token</param>
        /// <returns>
        ///     the <see cref="BarMatch"/> with <see cref="BarMatch.ID"/> of <paramref name="gameID"/>,
        ///     or <c>null</c> if it does not exist
        /// </returns>
        public async Task<BarMatch?> GetByID(string gameID, CancellationToken cancel) {
            string cacheKey = string.Format(CACHE_KEY_ID, gameID);

            if (_Cache.TryGetValue(cacheKey, out BarMatch? match) == false) {
                match = await _MatchDb.GetByID(gameID, cancel);

                _Cache.Set(cacheKey, match, new MemoryCacheEntryOptions() {
                    SlidingExpiration = TimeSpan.FromMinutes(5)
                });
            }

            return match;
        }

        /// <summary>
        ///     load a list of <see cref="BarMatch"/>s
        /// </summary>
        /// <param name="IDs">list of IDs to load the matches of</param>
        /// <param name="cancel">cancellation token</param>
        /// <returns></returns>
        public async Task<List<BarMatch>> GetByIDs(IEnumerable<string> IDs, CancellationToken cancel) {
            if (!IDs.Any()) {
                return new List<BarMatch>();
            }

            List<BarMatch> matches = [];

            List<string> localIDs = new(IDs);

            Stopwatch timer = Stopwatch.StartNew();
            // the .toList here is to make a copy, so its safe to remove entries from localIDs
            foreach (string ID in localIDs.ToList()) {
                cancel.ThrowIfCancellationRequested();

                string cacheKey = string.Format(CACHE_KEY_ID, ID);
                if (_Cache.TryGetValue(cacheKey, out BarMatch? match) == true && match != null) {
                    localIDs.Remove(ID);
                    matches.Add(match);
                }
            }
            long cacheMs = timer.ElapsedMilliseconds; timer.Restart();

            if (localIDs.Count > 0) {
                List<BarMatch> dbMatches = await _MatchDb.GetByIDs(localIDs, cancel);
                matches.AddRange(dbMatches);
            }

            long dbMs = timer.ElapsedMilliseconds; timer.Restart();

            foreach (BarMatch m in matches) {
                string cacheKey = string.Format(CACHE_KEY_ID, m.ID);
                _Cache.Set(cacheKey, m, new MemoryCacheEntryOptions() {
                    SlidingExpiration = TimeSpan.FromMinutes(5)
                });
            }

            //_Logger.LogTrace($"loaded matches by ids [count={IDs.Count()}] [cache={cacheMs}ms] [db={dbMs}ms]");

            return matches;
        }

        /// <summary>
        ///     get all matches stored. use this so carefully
        /// </summary>
        /// <param name="cancel">cancellation token</param>
        /// <returns>
        ///     a list containing all <see cref="BarMatch"/>s stored
        /// </returns>
        public Task<List<BarMatch>> GetAll(CancellationToken cancel) {
            return _MatchDb.GetAll(cancel);
        }

        /// <summary>
        ///     perform a search with a <see cref="BarMatchSearchParameters"/>
        /// </summary>
        /// <param name="parms">parameters used to construct the search</param>
        /// <param name="offset">offset into the list</param>
        /// <param name="limit">how many matches to return. may be less</param>
        /// <param name="currentUserID">ID of the user making the request, or <c>null</c> if no user</param>
        /// <param name="cancel">cancellation token</param>
        /// <returns></returns>
        public Task<List<BarMatch>> Search(BarMatchSearchParameters parms, int offset, int limit, long? currentUserID, CancellationToken cancel) {
            return _MatchDb.Search(parms, offset, limit, currentUserID, cancel);
        }

        public Task<Result<List<BarMatch>, string>> Search(SearchAst ast, CancellationToken cancel) {
            return _MatchDb.Search(ast, cancel);
        }

        /// <summary>
        ///     get all bar matches a user has played in, including any matches that would
        ///     be hidden due to match pools
        /// </summary>
        /// <param name="userID"></param>
        /// <param name="cancel"></param>
        /// <returns></returns>
        public async Task<List<BarMatch>> GetByUserID(long userID, CancellationToken cancel) {
            // caching here is mostly used to speed up full user stat fixes
            string cacheKey = string.Format(CACHE_KEY_GAMES_BY_USER, userID);
            if (_Cache.TryGetValue(cacheKey, out List<BarMatch>? matches) == false || matches == null) {
                matches = await _MatchDb.GetByUserID(userID, cancel);

                _Cache.Set(cacheKey, matches, new MemoryCacheEntryOptions() {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1)
                });
            }

            return matches;
        }

        /// <summary>
        ///     get the oldest match that Gex has stored
        /// </summary>
        public async Task<BarMatch?> GetOldestMatch(CancellationToken cancel) {
            if (_Cache.TryGetValue(CACHE_KEY_OLDEST, out BarMatch? oldest) == false) {
                oldest = await _MatchDb.GetOldestMatch(cancel);

                // cache for a day if found, otherwise just 10 seconds
                _Cache.Set(CACHE_KEY_OLDEST, oldest, new MemoryCacheEntryOptions() {
                    AbsoluteExpirationRelativeToNow = oldest == null ? TimeSpan.FromSeconds(10) : TimeSpan.FromDays(1)
                });
            }

            return oldest;
        }

        /// <summary>
        ///     get a list of unique engines across all stored matches
        /// </summary>
        public async Task<List<string>> GetUniqueEngines(CancellationToken cancel) {
            if (_Cache.TryGetValue(CACHE_KEY_UNIQUE_ENGINES, out List<string>? list) == false || list == null) {
                list = await _MatchDb.GetUniqueEngines(cancel);

                // TODO: inserting this can probably invalidate this cached value
                _Cache.Set(CACHE_KEY_UNIQUE_ENGINES, list, new MemoryCacheEntryOptions() {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
                });
            }

            return list;
        }

        /// <summary>
        ///     get a list of all unique game versions across all stored matches
        /// </summary>
        public async Task<List<string>> GetUniqueGameVersions(CancellationToken cancel) {
            if (_Cache.TryGetValue(CACHE_KEY_UNIQUE_GAME_VERSIONS, out List<string>? list) == false || list == null) {
                list = await _MatchDb.GetUniqueGameVersions(cancel);

                // TODO: inserting this can probably invalidate this cached value
                _Cache.Set(CACHE_KEY_UNIQUE_GAME_VERSIONS, list, new MemoryCacheEntryOptions() {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30)
                });
            }

            return list;
        }

        public Task Insert(BarMatch match, CancellationToken cancel) {
            string cacheKey = string.Format(CACHE_KEY_ID, match.ID);
            _Cache.Remove(cacheKey);
            return _MatchDb.Insert(match, cancel);
        }

        public Task Delete(string gameID) {
            string cacheKey = string.Format(CACHE_KEY_ID, gameID);
            _Cache.Remove(cacheKey);
            return _MatchDb.Delete(gameID);
        }

    }
}
