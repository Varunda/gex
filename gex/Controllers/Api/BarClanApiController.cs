using gex.Common.Models.User;
using gex.Common.Services.Repository;
using gex.Common.Services.Repository.Match;
using gex.Models;
using gex.Models.Api;
using gex.Models.Clan;
using gex.Services.Db.Clan;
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
        private readonly BarClanDb _ClanDb;
        private readonly BarClanMemberDb _ClanMemberDb;
        private readonly BarUserRepository _UserRepository;
        private readonly BarClanFavoriteMapDb _FavoriteMapDb;
        private readonly BarMatchRepository _MatchRepository;

        public BarClanApiController(ILogger<BarClanApiController> logger,
            BarClanDb clanDb, BarClanMemberDb clanMemberDb, BarUserRepository userRepository,
            BarClanFavoriteMapDb favoriteMapDb, BarMatchRepository matchRepository) {

            _Logger = logger;
            _ClanDb = clanDb;
            _ClanMemberDb = clanMemberDb;
            _UserRepository = userRepository;
            _FavoriteMapDb = favoriteMapDb;
            _MatchRepository = matchRepository;
        }

        [HttpGet]
        public async Task<ApiResponse<List<BarClan>>> GetClans(CancellationToken cancel = default) {
            List<BarClan> clans = await _ClanDb.GetVisible(cancel);
            return ApiOk(clans);
        }

        /// <summary>
        ///     get a <see cref="ApiBarClan"/> by ID (case-insensitive)
        /// </summary>
        /// <param name="clanId">ID of the bar clan. this is the tag</param>
        /// <param name="includeMembers">will <see cref="ApiBarClan.Members"/> be populated? defaults to false</param>
        /// <param name="includeUsers">will <see cref="ApiBarClan.MemberUsers"/> be populated? defaults to false</param>
        /// <param name="includeFavoriteMaps">will <see cref="ApiBarClan.FavoriteMaps"/> be populated? defaults to false</param>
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

            return ApiOk(ret);
        }

    }
}
