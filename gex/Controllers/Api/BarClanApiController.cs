using gex.Code;
using gex.Common.Models.User;
using gex.Common.Services.Repository;
using gex.Common.Services.Repository.Match;
using gex.Models;
using gex.Models.Api;
using gex.Models.Clan;
using gex.Models.Internal;
using gex.Models.Queues;
using gex.Services;
using gex.Services.Db.Clan;
using gex.Services.Queues;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Controllers.Api {

    [ApiController]
    [Route("/api/clan")]
    public class BarClanApiController : ApiControllerBase {

        private readonly ILogger<BarClanApiController> _Logger;
        private readonly ICurrentAccount _CurrentUser;

        private readonly BarClanDb _ClanDb;
        private readonly BarClanMemberDb _ClanMemberDb;
        private readonly BarClanActivityDb _ActivityDb;
        private readonly BarUserRepository _UserRepository;
        private readonly BarClanFavoriteMapDb _FavoriteMapDb;
        private readonly BarMatchRepository _MatchRepository;
        private readonly BaseQueue<BarClanMemberUpdateQueueEntry> _Queue;
        private readonly BarClanDiscoveryDb _ClanDiscoveryDb;
        private readonly BarClanMatchDb _ClanMatchDb;

        public BarClanApiController(ILogger<BarClanApiController> logger,
            BarClanDb clanDb, BarClanMemberDb clanMemberDb, BarUserRepository userRepository,
            BarClanFavoriteMapDb favoriteMapDb, BarMatchRepository matchRepository,
            ICurrentAccount currentUser, BarClanActivityDb activityDb,
            BaseQueue<BarClanMemberUpdateQueueEntry> queue, BarClanDiscoveryDb clanDiscoveryDb,
            BarClanMatchDb clanMatchDb) {

            _Logger = logger;
            _ClanDb = clanDb;
            _ClanMemberDb = clanMemberDb;
            _UserRepository = userRepository;
            _FavoriteMapDb = favoriteMapDb;
            _MatchRepository = matchRepository;
            _CurrentUser = currentUser;
            _ActivityDb = activityDb;
            _Queue = queue;
            _ClanDiscoveryDb = clanDiscoveryDb;
            _ClanMatchDb = clanMatchDb;
        }

        /// <summary>
        ///     get all <see cref="BarClan"/>s, optionally including ones that are not usually visible
        /// </summary>
        /// <param name="includeNotVisible">if clans with <see cref="BarClan.Visible"/> of false are included</param>
        /// <param name="cancel">cancellation token</param>
        /// <response code="200">
        ///     the response will contain a list of <see cref="BarClan"/>s
        /// </response>
        [HttpGet]
        public async Task<ApiResponse<List<BarClan>>> GetClans(
            [FromQuery] bool includeNotVisible = false,
            CancellationToken cancel = default
        ) {

            List<BarClan> clans = includeNotVisible == true
                ? await _ClanDb.GetAll(cancel)
                : await _ClanDb.GetVisible(cancel);

            return ApiOk(clans);
        }

        /// <summary>
        ///     get a <see cref="ApiBarClan"/> by ID (case-insensitive)
        /// </summary>
        /// <param name="clanId">ID of the bar clan. this is the tag</param>
        /// <param name="includeMembers">will <see cref="ApiBarClan.Members"/> be populated? defaults to false</param>
        /// <param name="includeUsers">will <see cref="ApiBarClan.MemberUsers"/> be populated? defaults to false</param>
        /// <param name="includeFavoriteMaps">will <see cref="ApiBarClan.FavoriteMaps"/> be populated? defaults to false</param>
        /// <param name="includeActivity">will <see cref="ApiBarClan.Activity"/> be populated? defaults to false</param>
        /// <param name="matchesToInclude">how many recent clan matches will be included in <see cref="ApiBarClan.Matches"/>? defaults to 0</param>
        /// <param name="cancel">cancellation token</param>
        /// <response code="200">
        ///     the response will contain a <see cref="ApiBarClan"/> for the clan with 
        ///     the ID of <paramref name="clanId"/>
        /// </response>
        /// <response code="204">
        ///     no clan with that ID exists
        /// </response>
        [HttpGet("{clanId}")]
        public async Task<ApiResponse<ApiBarClan>> GetClan(string clanId,
            [FromQuery] bool includeMembers = false,
            [FromQuery] bool includeUsers = false,
            [FromQuery] bool includeFavoriteMaps = false,
            [FromQuery] bool includeActivity = false,
            [FromQuery] int matchesToInclude = 0,
            CancellationToken cancel = default
        ) {

            BarClan? clan = await _ClanDb.GetByID(clanId.ToLower(), cancel);
            if (clan == null) {
                return ApiNoContent<ApiBarClan>();
            }

            ApiBarClan ret = new();
            ret.Clan = clan;
            ret.FirstGexMatch = (await _MatchRepository.GetOldestMatch(cancel))?.StartTime ?? DateTime.UtcNow;

            if (includeMembers == true || includeUsers == true) {
                ret.Members = await _ClanMemberDb.GetMembers(clan.ID, cancel);
            }

            if (includeUsers == true) {
                ret.MemberUsers = await _UserRepository.GetByIDs(ret.Members.Select(iter => iter.UserID), cancel);
            }

            if (includeFavoriteMaps == true) {
                ret.FavoriteMaps = await _FavoriteMapDb.GetByClanID(clan.ID, cancel);
            }

            if (includeActivity == true) {
                ret.Activity = await _ActivityDb.GetByClanID(clan.ID, cancel);
            }

            if (matchesToInclude > 0) {
                ret.Matches = (await _ClanMatchDb.GetByClanID(clan.ID, cancel))
                    .OrderByDescending(iter => iter.StartTime)
                    .Take(matchesToInclude)
                    .ToList();

                Dictionary<string, BarClan> allClans = ret.Matches.Count > 0 
                    ? (await _ClanDb.GetAll(cancel)).ToDictionary(iter => iter.ID)
                    : [];

                HashSet<string> oppClans = new HashSet<string>(ret.Matches.SelectMany(iter => iter.OpponentClans));
                foreach (string oppClan in oppClans) {
                    BarClan? c = allClans.GetValueOrDefault(oppClan);
                    if (c != null && (c.Visible || c.ForceVisible)) {
                        ret.MatchOpposingClans.Add(c);
                    }
                }
            }

            return ApiOk(ret);
        }

        /// <summary>
        ///     toggle the <see cref="BarClan.ForceVisible"/> flag of a clan
        /// </summary>
        /// <param name="clanID">ID of the clan</param>
        /// <param name="cancel">cancellation token</param>
        /// <response code="200">
        ///     the clan with <see cref="BarClan.ID"/> of <paramref name="clanID"/> successfully
        ///     had its <see cref="BarClan.ForceVisible"/> toggled
        /// </response>
        /// <response code="404">
        ///     no <see cref="BarClan"/> with <see cref="BarClan.ID"/> of <paramref name="clanID"/> exists
        /// </response>
        [HttpPost("{clanID}/toggle-force-visible")]
        [PermissionNeeded(AppPermission.GEX_CLAN_FORCE_VISIBLE)]
        [Authorize]
        public async Task<ApiResponse> ToggleForceVisible(string clanID, CancellationToken cancel = default) {
            AppAccount currentUser = await _CurrentUser.Get(cancel)
                ?? throw new InvalidOperationException($"how is current user null here");

            BarClan? clan = await _ClanDb.GetByID(clanID.ToLower(), cancel);
            if (clan == null) {
                return ApiNotFound($"{nameof(BarClan)} {clanID}");
            }

            clan.ForceVisible = !clan.ForceVisible;
            await _ClanDb.Upsert(clan, cancel);

            _Logger.LogInformation($"user toggled visibility of clan [clanID={clanID}] [force visibile={clan.ForceVisible}] [user={currentUser.Name}]");
            return ApiOk();
        }

        /// <summary>
        ///     queue a clan for update
        /// </summary>
        /// <param name="clanID">ID of the clan to update. case-insensitive</param>
        /// <param name="cancel">cancellation token</param>
        /// <response code="200">
        ///     the clan with ID of <paramref name="clanID"/> was successfully queued for update
        /// </response>
        /// <response code="404">
        ///     no clan with <see cref="BarClan.ID"/> of <paramref name="clanID"/> exists
        /// </response>
        [HttpPost("{clanID}/queue-update")]
        [PermissionNeeded(AppPermission.GEX_CLAN_FORCE_VISIBLE)]
        [Authorize]
        public async Task<ApiResponse> QueueUpdate(string clanID, CancellationToken cancel = default) {
            AppAccount currentUser = await _CurrentUser.Get(cancel)
                ?? throw new InvalidOperationException($"how is current user null here");

            BarClan? clan = await _ClanDb.GetByID(clanID.ToLower(), cancel);
            if (clan == null) {
                return ApiNotFound($"{nameof(BarClan)} {clanID}");
            }

            using CancellationTokenSource cts = new(TimeSpan.FromMinutes(3));
            List<BarClanDiscoveryEntry> discs = await _ClanDiscoveryDb.GetEntries(cts.Token);

            List<long> userIDs = discs.Where(iter => iter.Tag.ToLower() == clanID)
                .Select(iter => iter.UserID).ToList();

            if (userIDs.Count == 0) {
                _Logger.LogInformation($"ignoring clan member update due to having 0 members [clanId={clanID}]");
                return ApiOk();
            }

            _Queue.Queue(new BarClanMemberUpdateQueueEntry() {
                 ClanID = clan.ID,
                 UserIDs = userIDs,
                 Force = true,
            });

            _Logger.LogInformation($"queued clan for update [clanID={clan.ID}]");

            return ApiOk();
        }

    }
}
