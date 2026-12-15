using gex.Common.Code;
using gex.Common.Code.Constants;
using gex.Common.Models.Match;
using gex.Common.Models.User;
using gex.Common.Services.Db.Match;
using gex.Common.Services.Repository;
using gex.Common.Services.Repository.Match;
using gex.Models.Clan;
using gex.Models.Queues;
using gex.Services.Db.Clan;
using gex.Services.Db.UserStats;
using gex.Services.Queues;
using MathNet.Numerics;
using MathNet.Numerics.Statistics;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Metrics;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Services.Hosted.QueueProcessor {

    public class BarClanMemberDiscoveryQueueProcessor : BaseQueueProcessor<BarClanMemberUpdateQueueEntry> {

        private readonly BarUserRepository _UserRepository;
        private readonly BarClanDb _ClanDb;
        private readonly BarClanMemberDb _MemberDb;
        private readonly BarClanFavoriteMapDb _FavoriteMapDb;
        private readonly BarClanActivityDb _ActivityDb;
        private readonly BarMatchRepository _MatchRepository;
        private readonly BarUserSkillDb _UserSkillDb;
        private readonly BarMatchPlayerRepository _PlayerRepository;
        private readonly IBarMatchAllyTeamDb _AllyTeamDb;
        private readonly BarClanMatchDb _ClanMatchDb;

        /// <summary>
        ///		don't update quicker than every 5 minutes
        /// </summary>
        private static readonly Dictionary<string, DateTime> _LastUpdated = new();
        private static readonly TimeSpan _MapUpdateMinimumSpan = TimeSpan.FromMinutes(5);

        private const double MINIMUM_CERTAINITY = 8d;

        public BarClanMemberDiscoveryQueueProcessor(ILoggerFactory factory,
                BaseQueue<BarClanMemberUpdateQueueEntry> queue, ServiceHealthMonitor serviceHealthMonitor,
                BarUserRepository userRepository, BarClanDb clanDb,
                BarClanMemberDb memberDb, BarMatchRepository matchRepository,
                BarUserSkillDb userSkillDb, BarClanFavoriteMapDb favoriteMapDb,
                BarClanActivityDb activityDb, BarMatchPlayerRepository playerRepository,
                IBarMatchAllyTeamDb allyTeamDb, BarClanMatchDb clanMatchDb)
            : base("clan_member_discovery_queue", factory, queue, serviceHealthMonitor) {

            _UserRepository = userRepository;
            _ClanDb = clanDb;
            _MemberDb = memberDb;
            _MatchRepository = matchRepository;
            _UserSkillDb = userSkillDb;
            _FavoriteMapDb = favoriteMapDb;
            _ActivityDb = activityDb;
            _PlayerRepository = playerRepository;
            _AllyTeamDb = allyTeamDb;
            _ClanMatchDb = clanMatchDb;
        }

        protected override async Task<bool> _ProcessQueueEntry(BarClanMemberUpdateQueueEntry entry, CancellationToken cancel) {
            if (entry.UserIDs.Count < 5) {
                return false;
            }

            if (_LastUpdated.ContainsKey(entry.ClanID) == true) {
                TimeSpan diff = DateTime.UtcNow - _LastUpdated.GetValueOrDefault(entry.ClanID);
                if (diff <= _MapUpdateMinimumSpan && entry.Force == false) {
                    _Logger.LogDebug($"clan was recently updated, not updating again [clanID={entry.ClanID}] [diff={diff}]");
                    return false;
                }
            }

            Stopwatch stepTimer = Stopwatch.StartNew();
            Stopwatch allTimer = Stopwatch.StartNew();

            _Logger.LogDebug($"performing clan member discovery [id={entry.ClanID}]");

            (
                Dictionary<long, BarClanMember> members,
                List<BarClanFavoriteMap> mapsPlayed,
                List<BarClanActivityEntry> activity,
                List<BarClanMatch> clanMatches
            ) = await BuildMembership(entry, cancel);

            long buildDataMs = stepTimer.ElapsedMilliseconds; stepTimer.Restart();

            if (members.Count <= 4) {
                _Logger.LogInformation($"not enough members found for clan [clanId={entry.ClanID}] [found={members.Count}]");
                return true;
            }

            // update the certainity of each clan member
            List<BarClanMember> memberList = members.Values.ToList();
            foreach (BarClanMember member in memberList) {
                if (member.GamesWithClan == 0) {
                    member.Certainity = 0;
                } else {
                    member.Certainity = ((double)member.GamesWithClan / member.GamesPlayed) * ((double)member.Certainity / member.GamesWithClan) * 100d;
                }

                member.Visible = member.Certainity >= 2 || member.GamesWithClan >= 15;
            }

            double avgCert = memberList.Average(iter => iter.Certainity);
            _Logger.LogDebug($"certainity that clan is an actual clan [clanId={entry.ClanID}] [cert={avgCert}]");

            BarClan clan = (await _ClanDb.GetByID(entry.ClanID, cancel)) ?? new BarClan() { ID = entry.ClanID.ToLower() };
            clan.Certainity = avgCert;
            clan.Visible = avgCert >= MINIMUM_CERTAINITY;
            clan.LastUpdated = DateTime.UtcNow;
            clan.Founded = memberList.Min(iter => iter.Joined);
            clan.PlayerCount = memberList.Count(iter => iter.Visible == true);
            clan.ActivePlayers = memberList.Count(iter => iter.Visible == true && (DateTime.UtcNow - iter.LastClanMatch <= TimeSpan.FromDays(30)));

            // find the most common tag used (for example, from [Tag, tag, Tag], this would be Tag
            clan.Tag = memberList.Select(iter => iter.Tag)
                .GroupBy(iter => iter)
                .OrderByDescending(iter => iter.Count()).ThenBy(iter => iter.Key)
                .Select(iter => iter.Key).FirstOrDefault()
                ?? throw new InvalidOperationException($"failed to find most common key");

            long updateClanData = stepTimer.ElapsedMilliseconds; stepTimer.Restart();

            // update the skill fields of clan and all the members
            List<double> skills = [];
            Dictionary<byte, int> favGamemodes = [];
            await _MemberDb.DeleteByClanID(entry.ClanID, cancel);
            foreach (BarClanMember member in memberList) {
                if (member.Visible == true) {
                    List<BarUserSkill> userSkill = await _UserSkillDb.GetByUserID(member.UserID, cancel);
                    if (userSkill.Count > 0) {
                        BarUserSkill max = userSkill.MaxBy(iter => iter.Skill)!;
                        member.Rating = max.Skill;
                        member.RatingGamemode = max.Gamemode;
                        skills.Add(member.Rating);
                    }

                    favGamemodes[member.FavoriteGamemode] = favGamemodes.GetValueOrDefault(member.FavoriteGamemode) + 1;
                }

                await _MemberDb.Upsert(member, cancel);
            }
            long updateMemberMs = stepTimer.ElapsedMilliseconds; stepTimer.Restart();

            clan.FavoriteGamemode = favGamemodes.OrderByDescending(iter => iter.Value).FirstOrDefault().Key;
            clan.FavoriteMap = mapsPlayed.MaxBy(iter => iter.PlayCount)?.MapName ?? "";
            if (skills.Count > 0) {
                clan.MedianSkill = skills.Median();
            }
            clan.GamesTogether = clanMatches.Count;
            await _ClanDb.Upsert(clan, cancel);
            long updateClanMs = stepTimer.ElapsedMilliseconds; stepTimer.Restart();

            // update favorite maps
            await _FavoriteMapDb.UpdateList(mapsPlayed, cancel);
            long updateMapMs = stepTimer.ElapsedMilliseconds; stepTimer.Restart();

            // update activity
            foreach (BarClanActivityEntry act in activity) {
                await _ActivityDb.Upsert(act, cancel);
            }
            long updateActivityMs = stepTimer.ElapsedMilliseconds; stepTimer.Restart();

            // clan matches
            await _ClanMatchDb.DeleteByClanID(entry.ClanID, cancel);
            foreach (BarClanMatch match in clanMatches) {
                await _ClanMatchDb.Insert(match, cancel);
            }

            _LastUpdated[entry.ClanID] = DateTime.UtcNow;

            _Logger.LogInformation($"performed clan update [clan={entry.ClanID}] [timer={allTimer.ElapsedMilliseconds}ms] "
                + $"[build data={buildDataMs}ms] [update clan data={updateClanData}ms] [update member={updateMemberMs}ms] "
                + $"[clan db update={updateClanMs}ms] [map db update={updateMapMs}ms] [update activity={updateActivityMs}ms]");

            return true;
        }

        /// <summary>
        ///     build a membership dictionary of a clan
        /// </summary>
        /// <param name="entry"></param>
        /// <param name="cancel"></param>
        /// <returns></returns>
        private async Task<(
            Dictionary<long, BarClanMember>,
            List<BarClanFavoriteMap>,
            List<BarClanActivityEntry>,
            List<BarClanMatch>
        )> BuildMembership(
            BarClanMemberUpdateQueueEntry entry, CancellationToken cancel
        ) {

            Dictionary<long, BarClanMember> members = [];
            Dictionary<string, BarClanFavoriteMap> mapsPlayed = [];

            Dictionary<int, Dictionary<int, int>> activity = new Dictionary<int, Dictionary<int, int>>() {
                { 0, [] },
                { 1, [] },
                { 2, [] },
                { 3, [] },
                { 4, [] },
                { 5, [] },
                { 6, [] },
            };

            Dictionary<string, BarClanMatch> clanMatches = [];

            List<BarMatchPlayer> players = [];
            foreach (long userID in entry.UserIDs.Distinct()) {
                BarUser? user = await _UserRepository.GetByID(userID, cancel);
                if (user == null) {
                    _Logger.LogWarning($"missing user [userID={userID}] [clan={entry.ClanID}]");
                    continue;
                }

                // check if the user is currently in clan
                string? currentTag = ClanNameExtractor.GetClanName(user.Username);
                if (currentTag == null || (currentTag.Equals(entry.ClanID, StringComparison.OrdinalIgnoreCase)) == false) {
                    continue;
                }

                BarClanMember member = members.GetValueOrDefault(userID) ?? new();
                if (members.ContainsKey(userID) == false) {
                    member.UserID = userID;
                    member.ClanID = entry.ClanID.ToLower();
                    member.Tag = currentTag;
                    member.Joined = DateTime.MaxValue;
                    member.LastClanMatch = DateTime.MinValue;
                    members.Add(userID, member);
                }

                List<BarMatchPlayer> userPlayers = await _PlayerRepository.GetByUserID(userID, cancel);

                IEnumerable<string> gameIDs = userPlayers.Select(iter => iter.GameID);
                Dictionary<string, BarMatch> matches = (await _MatchRepository.GetByIDs(gameIDs, cancel)).ToDictionary(iter => iter.ID);

                Dictionary<string, List<BarMatchPlayer>> matchPlayersDict = [];
                foreach (BarMatchPlayer player in await _PlayerRepository.GetByGameIDs(gameIDs, cancel)) {
                    if (matchPlayersDict.ContainsKey(player.GameID) == false) {
                        matchPlayersDict.Add(player.GameID, new List<BarMatchPlayer>());
                    }

                    matchPlayersDict[player.GameID].Add(player);
                }

                Dictionary<string, List<BarMatchAllyTeam>> allyTeams = [];
                foreach (BarMatchAllyTeam allyTeam in await _AllyTeamDb.GetByGameIDs(gameIDs, cancel)) {
                    if (allyTeams.ContainsKey(allyTeam.GameID) == false) {
                        allyTeams.Add(allyTeam.GameID, new List<BarMatchAllyTeam>());
                    }

                    allyTeams[allyTeam.GameID].Add(allyTeam);
                }

                Dictionary<byte, int> gamemodesPlayed = [];

                foreach (BarMatchPlayer p in userPlayers) {
                    List<BarMatchPlayer> matchPlayers = matchPlayersDict.GetValueOrDefault(p.GameID) ?? [];

                    BarMatchPlayer? userMatchPlayer = matchPlayers.FirstOrDefault(iter => iter.UserID == userID);
                    if (userMatchPlayer == null) {
                        _Logger.LogWarning($"user was in a game but doesn't have a BarMatchPlayer? [gameID={p.GameID}] [userID={userID}]");
                        continue;
                    }

                    BarMatch? match = matches.GetValueOrDefault(p.GameID);
                    string? gameTag = ClanNameExtractor.GetClanName(p.Name)?.ToLower();
                    if (entry.ClanID.Equals(gameTag, StringComparison.OrdinalIgnoreCase) == false) {
                        continue;
                    }

                    bool gameWithClan = false;
                    foreach (BarMatchPlayer matchPlayer in matchPlayers) {
                        if (matchPlayer.UserID == userID) {
                            continue;
                        }

                        string? playerTag = ClanNameExtractor.GetClanName(matchPlayer.Name);
                        if (entry.ClanID.Equals(playerTag, StringComparison.OrdinalIgnoreCase) == false) {
                            continue;
                        }

                        if (match?.Gamemode == BarGamemode.DUEL || match?.Gamemode == BarGamemode.FFA || matchPlayer.AllyTeamID == userMatchPlayer.AllyTeamID) {
                            member.Certainity += 1;
                            gameWithClan = true;
                        }
                    }

                    if (gameWithClan == true) {
                        member.GamesWithClan += 1;

                        // update joined (first match) of the member
                        if (match != null) {
                            if (match.StartTime < member.Joined) {
                                member.Joined = match.StartTime;
                            }
                            if (match.StartTime > member.LastClanMatch) {
                                member.LastClanMatch = match.StartTime;
                            }
                        }

                        int clanAllyTeamID = userMatchPlayer.AllyTeamID;
                        if (match != null && clanMatches.ContainsKey(match.ID) == false) {
                            BarMatchAllyTeam? clanAllyTeam = (allyTeams.GetValueOrDefault(match.ID) ?? [])
                                .FirstOrDefault(iter => iter.AllyTeamID == clanAllyTeamID);

                            if (clanAllyTeam == null) {
                                _Logger.LogWarning($"missing ally team for game [gameID={match.ID}] [allyTeamID={clanAllyTeamID}]");
                            } else {
                                clanMatches.Add(match.ID, new BarClanMatch() {
                                    ClanID = entry.ClanID,
                                    GameID = match.ID,
                                    Map = match.Map,
                                    StartTime = match.StartTime,
                                    Gamemode = match.Gamemode,
                                    Won = clanAllyTeam.Won,

                                    MemberIDs = matchPlayers.
                                        Where(iter => {
                                            return ClanNameExtractor.GetClanName(iter.Name)?.ToLower() == entry.ClanID
                                                && (iter.AllyTeamID == clanAllyTeamID || match.Gamemode == BarGamemode.DUEL
                                                    || match.Gamemode == BarGamemode.FFA);
                                        })
                                        .Select(iter => iter.UserID).Distinct().ToList(),

                                    OpponentClans = matchPlayers
                                        .Where(iter => iter.AllyTeamID != clanAllyTeamID)
                                        .Select(iter => ClanNameExtractor.GetClanName(iter.Name))
                                        .Where(iter => iter != null && iter != entry.ClanID).Select(iter => iter!.ToLower())
                                        .GroupBy(iter => iter)
                                        .Where(iter => iter.Count() > 1)
                                        .Select(iter => iter.Key).ToList()
                                });
                            }
                            gamemodesPlayed[match.Gamemode] = gamemodesPlayed.GetValueOrDefault(match.Gamemode) + 1;

                            BarClanFavoriteMap favMap = mapsPlayed.GetValueOrDefault(match.Map) ?? new() {
                                ClanID = entry.ClanID,
                                MapName = match.Map,
                                PlayCount = 0,
                                LastPlayed = match.StartTime,
                            };

                            if (match.StartTime > favMap.LastPlayed) {
                                favMap.LastPlayed = match.StartTime;
                            }
                            favMap.PlayCount += 1;

                            if (match.Gamemode != BarGamemode.DUEL && clanAllyTeam != null) {
                                if (clanAllyTeam.Won == true) {
                                    favMap.WinCount += 1;
                                } else {
                                    favMap.LossCount += 1;
                                }
                            }

                            mapsPlayed[favMap.MapName] = favMap;

                            int dayOfWeek = (int)match.StartTime.DayOfWeek;
                            int hourOfDay = match.StartTime.Hour;

                            Dictionary<int, int> dayActivity = activity.GetValueOrDefault(dayOfWeek) ?? [];
                            dayActivity[hourOfDay] = dayActivity.GetValueOrDefault(hourOfDay) + 1;

                            activity[dayOfWeek] = dayActivity;
                        }
                    }

                    member.GamesPlayed += 1;
                }

                member.FavoriteGamemode = gamemodesPlayed.OrderByDescending(iter => iter.Value).FirstOrDefault().Key;
            }

            List<BarClanActivityEntry> activityList = [];
            foreach (KeyValuePair<int, Dictionary<int, int>> day in activity) {
                BarClanActivityEntry iter = new();
                iter.ClanID = entry.ClanID;
                iter.DayOfWeek = day.Key;

                iter.Hour0 = day.Value.GetValueOrDefault(0);
                iter.Hour1 = day.Value.GetValueOrDefault(1);
                iter.Hour2 = day.Value.GetValueOrDefault(2);
                iter.Hour3 = day.Value.GetValueOrDefault(3);
                iter.Hour4 = day.Value.GetValueOrDefault(4);
                iter.Hour5 = day.Value.GetValueOrDefault(5);
                iter.Hour6 = day.Value.GetValueOrDefault(6);
                iter.Hour7 = day.Value.GetValueOrDefault(7);
                iter.Hour8 = day.Value.GetValueOrDefault(8);
                iter.Hour9 = day.Value.GetValueOrDefault(9);
                iter.Hour10 = day.Value.GetValueOrDefault(10);
                iter.Hour11 = day.Value.GetValueOrDefault(11);
                iter.Hour12 = day.Value.GetValueOrDefault(12);
                iter.Hour13 = day.Value.GetValueOrDefault(13);
                iter.Hour14 = day.Value.GetValueOrDefault(14);
                iter.Hour15 = day.Value.GetValueOrDefault(15);
                iter.Hour16 = day.Value.GetValueOrDefault(16);
                iter.Hour17 = day.Value.GetValueOrDefault(17);
                iter.Hour18 = day.Value.GetValueOrDefault(18);
                iter.Hour19 = day.Value.GetValueOrDefault(19);
                iter.Hour20 = day.Value.GetValueOrDefault(20);
                iter.Hour21 = day.Value.GetValueOrDefault(21);
                iter.Hour22 = day.Value.GetValueOrDefault(22);
                iter.Hour23 = day.Value.GetValueOrDefault(23);

                activityList.Add(iter);
            }

            return (members, mapsPlayed.Values.ToList(), activityList, clanMatches.Values.ToList());
        }

    }
}
