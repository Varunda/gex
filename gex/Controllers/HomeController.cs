using gex.Code;
using gex.Common.Code.Constants;
using gex.Common.Models.Map;
using gex.Common.Models.Match;
using gex.Common.Models.Options;
using gex.Common.Models.User;
using gex.Common.Services.Db.Match;
using gex.Common.Services.Repository;
using gex.Common.Services.Repository.Match;
using gex.Models.Clan;
using gex.Models.Db;
using gex.Models.Internal;
using gex.Services;
using gex.Services.Db;
using gex.Services.Db.Account;
using gex.Services.Db.Clan;
using gex.Services.Db.Match;
using gex.Services.Repositories;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Controllers {

    public class HomeController : Controller {

        private readonly ILogger<HomeController> _Logger;

        private readonly IHttpContextAccessor _HttpContextAccessor;
        private readonly HttpUtilService _HttpUtil;
        private readonly IOptions<FileStorageOptions> _Options;

        private readonly ICurrentAccount _CurrentUser;
        private readonly AppAccountDbStore _AccountDb;

        private readonly BarMatchRepository _MatchRepository;
        private readonly IBarMatchAllyTeamDb _AllyTeamDb;
        private readonly BarMatchPlayerRepository _PlayerRepository;
        private readonly BarMapRepository _MapRepository;
        private readonly BarUserRepository _UserRepository;
        private readonly MatchPoolRepository _MatchPoolRepository;
        private readonly MatchPoolEntryDb _PoolEntryDb;
        private readonly BarClanDb _ClanDb;

        public HomeController(ILogger<HomeController> logger,
            IHttpContextAccessor httpContextAccessor, HttpUtilService httpUtil,
            IOptions<FileStorageOptions> options, BarMatchRepository matchRepository,
            IBarMatchAllyTeamDb allyTeamDb, BarMatchPlayerRepository playerRepository,
            BarMapRepository mapRepository, BarUserRepository userRepository,
            ICurrentAccount currentUser, AppAccountDbStore accountDb,
            MatchPoolRepository matchPoolRepository, MatchPoolEntryDb poolEntryDb,
            BarClanDb clanDb) {

            _Logger = logger;
            _HttpContextAccessor = httpContextAccessor;
            _HttpUtil = httpUtil;
            _Options = options;

            _CurrentUser = currentUser;
            _AccountDb = accountDb;

            _MatchRepository = matchRepository;
            _AllyTeamDb = allyTeamDb;
            _PlayerRepository = playerRepository;
            _MapRepository = mapRepository;
            _UserRepository = userRepository;
            _MatchPoolRepository = matchPoolRepository;
            _PoolEntryDb = poolEntryDb;
            _ClanDb = clanDb;
        }

        public IActionResult Index() {
            return View();
        }

        [HttpGet("login")]
        public async Task<IActionResult> Login(string returnUrl = "index",
            CancellationToken cancel = default) {

            IRequestCookieCollection? cookies = _HttpContextAccessor.HttpContext?.Request.Cookies;
            if (cookies != null) {
                ulong? discordID = await _CurrentUser.GetDiscordID();

                if (discordID != null) {
                    AppAccount? user = await _AccountDb.GetByDiscordID(discordID.Value, cancel);
                    if (user == null) {
                        user = new AppAccount();
                        user.DiscordID = discordID.Value;
                        user.Timestamp = DateTime.UtcNow;
                        user.Name = await _CurrentUser.GetClaim(ClaimTypes.Name, cancel) ?? $"<no name claim {user.DiscordID}>";
                        await _AccountDb.Insert(user, cancel);
                        _Logger.LogInformation($"created new account [name={user.Name}] [discordID={user.DiscordID}]");
                    } else {
                        user.Name = await _CurrentUser.GetClaim(ClaimTypes.Name, cancel) ?? $"";
                    }
                }

                if (discordID != null && cookies.TryGetValue("return-url", out string? url) == true) {
                    _Logger.LogInformation($"login get [url={url}] [discordID={discordID}]");
                    // expire the return-url cookie right away
                    Response.Cookies.Append("return-url", "", new CookieOptions() {
                        MaxAge = TimeSpan.Zero,
                        Expires = DateTimeOffset.UtcNow.AddSeconds(-1)
                    });
                    return Redirect(url);
                }
            }

            return View();
        }

        [Authorize]
        [HttpPost("login")]
        public IActionResult LoginPost() {
            IRequestCookieCollection? cookies = _HttpContextAccessor.HttpContext?.Request.Cookies;
            if (cookies != null) {
                if (cookies.TryGetValue("return-url", out string? url) == true) {
                    // expire the return-url cookie right away
                    Response.Cookies.Append("return-url", "", new CookieOptions() {
                        MaxAge = TimeSpan.Zero,
                        Expires = DateTimeOffset.UtcNow.AddSeconds(-1)
                    });
                    return Redirect(url);
                }
            }

            return Redirect("index");
        }

        [Authorize]
        [PermissionNeeded(AppPermission.APP_ACCOUNT_ADMIN)]
        public IActionResult AccountManagement() {
            return View();
        }

        public IActionResult Health() {
            return View();
        }

        [Authorize]
        [PermissionNeeded(AppPermission.APP_ACCOUNT_ADMIN)]
        public IActionResult Cache() {
            return View();
        }

        public async Task<IActionResult> Match(string gameID, CancellationToken cancel) {
            try {
                string? ogDesc = null;
                await Task.Run(async () => {
                    BarMatch? match = await _MatchRepository.GetByID(gameID, cancel);

                    if (match == null) {
                        return;
                    }

                    if (match.PlayerCount == 2) {
                        List<BarMatchPlayer> players = await _PlayerRepository.GetByGameID(gameID, cancel);
                        if (players.Count != 2) {
                            _Logger.LogWarning($"expected 2 players from a match with a player count of 2 [gameID={gameID}] [player.Count={players.Count}]");
                            return;
                        }

                        ogDesc = $"Duel: {players[0].Name} / {players[1].Name}";
                    } else {
                        List<BarMatchAllyTeam> allyTeams = await _AllyTeamDb.GetByGameID(gameID, cancel);
                        if (allyTeams.Count == 0) {
                            _Logger.LogWarning($"expected at least 1 ally team [gameID={gameID}]");
                            return;
                        }

                        int biggestTeam = allyTeams.Select(iter => iter.PlayerCount).Max();
                        // FFA
                        if (biggestTeam == 1) {
                            ogDesc = $"{allyTeams.Count}-way FFA";
                        } else {
                            ogDesc = $"{BarGamemode.GetName(match.Gamemode)}: " + string.Join(" v ", allyTeams.Select(iter => iter.PlayerCount));
                        }
                    }

                    ogDesc += $" on {match.Map}";
                }, cancel).WaitAsync(TimeSpan.FromSeconds(1), cancel);

                ViewBag.OgDescription = ogDesc;
            } catch (Exception) {
                _Logger.LogWarning($"failed to generate og:description within 1s [gameID={gameID}]");
            }

            return View();
        }

        public new async Task<IActionResult> User(int userID, CancellationToken cancel) {
            try {
                string? ogDesc = null;
                await Task.Run(async () => {
                    BarUser? user = await _UserRepository.GetByID(userID, cancel);

                    if (user == null) {
                        return;
                    }

                    ogDesc = $"View user stats for {user.Username}";
                }, cancel).WaitAsync(TimeSpan.FromSeconds(1), cancel);

                ViewBag.OgDescription = ogDesc;
            } catch (Exception) {
                _Logger.LogWarning($"failed to generate og:description for user within 1s [userID={userID}]");
            }

            return View();
        }

        public IActionResult Legal() {
            return View();
        }

        public IActionResult Users() {
            return View();
        }

        public IActionResult Faq() {
            return View();
        }

        [PermissionNeeded(AppPermission.GEX_MATCH_UPLOAD)]
        [Authorize]
        public IActionResult Upload() {
            return View();
        }

        public async Task<IActionResult> Logout(string? returnUrl = null) {
            await HttpContext.SignOutAsync();

            if (returnUrl == null) {
                return RedirectToAction("Index", "Home");
            }

            return Redirect(returnUrl);
        }

        /// <summary>
        ///     action to download a replay file
        /// </summary>
        /// <param name="gameID">ID of the game to get the replay file of</param>
        /// <returns></returns>
        public async Task<IActionResult> DownloadMatch(string gameID) {
            BarMatch? match = await _MatchRepository.GetByID(gameID, CancellationToken.None);
            if (match == null) {
                return NotFound();
            }

            List<MatchPoolEntry> poolEntries = await _PoolEntryDb.GetByMatchID(gameID, CancellationToken.None);
            if (poolEntries.Count > 0) {
                AppAccount? currentUser = await _CurrentUser.Get(CancellationToken.None);

                bool canView = false;
                foreach (MatchPoolEntry entry in poolEntries) {
                    canView |= await _MatchPoolRepository.CanView(entry.PoolID, currentUser?.ID, CancellationToken.None);
                    if (canView == true) {
                        break;
                    }
                }

                if (canView == false) {
                    return StatusCode(403, $"{nameof(BarMatch)} {gameID} is in a match pool that is hidden");
                }
            }

            string path = Path.Join(_Options.Value.ReplayLocation, match.FileName);

            FileStream fs = System.IO.File.OpenRead(path);
            return File(fs, "application/octet-stream", fileDownloadName: match.FileName, false);
        }

        /// <summary>
        ///     action to view map data
        /// </summary>
        /// <param name="filename"></param>
        /// <param name="cancel"></param>
        /// <returns></returns>
        public async Task<IActionResult> Map(string filename, CancellationToken cancel) {
            try {
                string? ogDesc = null;

                await Task.Run(async () => {
                    BarMap? map = await _MapRepository.GetByFileName(filename, cancel);

                    if (map == null) {
                        return;
                    }

                    ogDesc = $"View map info for {map.Name} by {map.Author}";
                }, cancel).WaitAsync(TimeSpan.FromSeconds(1), cancel);

                ViewBag.OgDescription = ogDesc;
            } catch (Exception ex) {
                _Logger.LogError(ex, $"failed to generate og:description for map [filename={filename}]");
            }

            return View();
        }

        /// <summary>
        ///     action to open a map by it's name, rather than its filename
        /// </summary>
        /// <param name="mapName"></param>
        /// <param name="cancel"></param>
        /// <returns></returns>
        public async Task<IActionResult> MapName(string mapName, CancellationToken cancel) {
            BarMap? map = await _MapRepository.GetByName(mapName, cancel);

            if (map == null) {
                return RedirectToAction("Maps", "Home");
            }

            return Redirect($"/map/{map.FileName}");
        }

        /// <summary>
        ///     action to list all maps
        /// </summary>
        /// <returns></returns>
        public IActionResult Maps() {
            return View();
        }

        /// <summary>
        ///     action to view recent games
        /// </summary>
        /// <returns></returns>
        public IActionResult Recent() {
            return View();
        }

        public IActionResult Unit() {
            return View();
        }

        public IActionResult Leaderboard() {
            return View();
        }

        public IActionResult Pools() {
            return View();
        }

        /// <summary>
        ///     action to view a match pool
        /// </summary>
        public async Task<IActionResult> Pool(long poolID, CancellationToken cancel) {
            try {
                string? ogDesc = null;

                await Task.Run(async () => {
                    MatchPool? pool = await _MatchPoolRepository.GetByID(poolID, cancel);
                    if (pool == null) {
                        return;
                    }

                    if (pool.HideUntil != null && pool.HideUntil > DateTime.UtcNow) {
                        return;
                    }

                    ogDesc = $"View matches for {pool.Name}";
                }, cancel).WaitAsync(TimeSpan.FromSeconds(1), cancel);

                ViewBag.OgDescription = ogDesc;
            } catch (Exception ex) {
                _Logger.LogError(ex, $"failed to generate og:description for match pool [poolID={poolID}]");
            }

            return View();
        }

        public IActionResult MultiStats() {
            return View();
        }

        public IActionResult RecentMaps() {
            return View();
        }

        public IActionResult Units() {
            return View();
        }

        public IActionResult FixMatches() {
            return View();
        }

        public IActionResult UnitLeaderboard() {
            return View();
        }

        public IActionResult MapRotations() {
            return View();
        }

        public IActionResult Settings() {
            return View();
        }

        [HttpGet("gex.lua")]
        public IActionResult GexLua() {
            FileStream fs = System.IO.File.OpenRead("gex.lua");
            return File(fs, "text/plain");
        }

        [HttpGet("BYAR.lua")]
        public IActionResult BYARLua() {
            FileStream fs = System.IO.File.OpenRead("BYAR.lua");
            return File(fs, "text/plain");
        }

        public IActionResult MapMod() {
            return View();
        }

        [Authorize]
        [PermissionNeeded(AppPermission.GEX_DEV)]
        public IActionResult GexImport() {
            return View();
        }

        public IActionResult Tweaks() {
            return View();
        }

        public IActionResult Clans() {
            return View();
        }

        public async Task<IActionResult> Clan(string clanID, [FromQuery] bool embed = false, CancellationToken cancel = default) {
            try {
                string? ogDesc = null;

                await Task.Run(async () => {
                    BarClan? clan = await _ClanDb.GetByID(clanID.ToLower(), cancel);
                    if (clan == null) {
                        return;
                    }

                    ogDesc = $"View clan stats for {clan.Tag}";
                }, cancel).WaitAsync(TimeSpan.FromSeconds(1), cancel);

                ViewBag.OgDescription = ogDesc;
            } catch (Exception ex) {
                _Logger.LogError(ex, $"failed to generate og:description for clan [clanID={clanID}]");
            }

            if (embed == true) {
                ViewBag.EmbedImage = true;
                ViewBag.ClanID = clanID;
                ViewBag.HideLogo = true;
            }

            return View();
        }



    }
}
