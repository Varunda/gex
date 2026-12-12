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
using MathNet.Numerics.Statistics;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Services.Hosted.QueueProcessor {

    public class BarClanMemberDiscoveryQueueProcessor : BaseQueueProcessor<BarClanMemberUpdateQueueEntry> {

        private readonly IBarMatchPlayerDb _PlayerDb;
        private readonly BarUserRepository _UserRepository;
        private readonly BarClanDb _ClanDb;
        private readonly BarClanMemberDb _MemberDb;
        private readonly BarClanFavoriteMapDb _FavoriteMapDb;
        private readonly BarMatchRepository _MatchRepository;
        private readonly BarUserSkillDb _UserSkillDb;

        private const double MINIMUM_CERTAINITY = 8d;

        public BarClanMemberDiscoveryQueueProcessor(ILoggerFactory factory,
                BaseQueue<BarClanMemberUpdateQueueEntry> queue, ServiceHealthMonitor serviceHealthMonitor,
                IBarMatchPlayerDb playerDb, BarUserRepository userRepository,
                BarClanDb clanDb, BarClanMemberDb memberDb,
                BarMatchRepository matchRepository, BarUserSkillDb userSkillDb,
                BarClanFavoriteMapDb favoriteMapDb)
            : base("clan_member_discovery_queue", factory, queue, serviceHealthMonitor) {

            _PlayerDb = playerDb;
            _UserRepository = userRepository;
            _ClanDb = clanDb;
            _MemberDb = memberDb;
            _MatchRepository = matchRepository;
            _UserSkillDb = userSkillDb;
            _FavoriteMapDb = favoriteMapDb;
        }

        protected override async Task<bool> _ProcessQueueEntry(BarClanMemberUpdateQueueEntry entry, CancellationToken cancel) {
            if (entry.UserIDs.Count < 5) {
                return false;
            }

            _Logger.LogInformation($"performing clan member discovery [id={entry.ClanID}]");

            (Dictionary<long, BarClanMember> members, Dictionary<string, int> mapsPlayed) = await BuildMembership(entry, cancel);
            if (members.Count <= 4) {
                _Logger.LogInformation($"found no members for clan [clanId={entry.ClanID}]");
                return true;
            }

            // normalize certainity based on the max
            double max = members.Values.Max(iter => iter.Certainity);
            List<BarClanMember> memberList = members.Values.ToList();
            foreach (BarClanMember member in memberList) {
                if (member.GamesWithClan == 0) {
                    member.Certainity = 0;
                } else {
                    if (member.UserID == 76907) {
                        _Logger.LogDebug($"a");
                    }

                    member.Certainity = ((double)member.GamesWithClan / member.GamesPlayed) * ((double)member.Certainity / member.GamesWithClan) * 100d;
                }
            }

            double avgCert = memberList.Average(iter => iter.Certainity);
            _Logger.LogInformation($"certainity that clan is an actual clan [clanId={entry.ClanID}] [cert={avgCert}] [max={max}]");

            BarClan clan = (await _ClanDb.GetByID(entry.ClanID, cancel)) ?? new BarClan() { ID = entry.ClanID.ToLower() };
            clan.Certainity = avgCert;
            clan.Visible = avgCert >= MINIMUM_CERTAINITY;
            clan.LastUpdated = DateTime.UtcNow;
            clan.Founded = memberList.Min(iter => iter.Joined);
            clan.PlayerCount = memberList.Count(iter => iter.Certainity >= 2 || iter.GamesWithClan >= 15);

            // find the most common tag used (for example, from [Tag, tag, Tag], this would be Tag
            clan.Tag = memberList.Select(iter => iter.Tag)
                .GroupBy(iter => iter)
                .OrderByDescending(iter => iter.Count()).ThenBy(iter => iter.Key)
                .Select(iter => iter.Key).FirstOrDefault()
                ?? throw new InvalidOperationException($"failed to find most common key");

            List<double> skills = [];
            Dictionary<byte, int> favGamemodes = [];
            foreach (BarClanMember member in memberList) {
                List<BarUserSkill> userSkill = await _UserSkillDb.GetByUserID(member.UserID, cancel);
                if (userSkill.Count > 0) {
                    skills.Add(userSkill.MaxBy(iter => iter.Skill)!.Skill);
                }

                favGamemodes[member.FavoriteGamemode] = favGamemodes.GetValueOrDefault(member.FavoriteGamemode) + 1;

                await _MemberDb.Upsert(member, cancel);
            }

            List<KeyValuePair<string, int>> favoriteMaps = mapsPlayed.OrderByDescending(iter => iter.Value).Take(5).ToList();

            clan.FavoriteGamemode = favGamemodes.OrderByDescending(iter => iter.Value).FirstOrDefault().Key;
            clan.FavoriteMap = favoriteMaps.FirstOrDefault().Key;
            clan.MedianSkill = skills.Median();
            await _ClanDb.Upsert(clan, cancel);

            List<BarClanFavoriteMap> favMaps = favoriteMaps.Select(iter => {
                return new BarClanFavoriteMap() {
                    ClanID = entry.ClanID,
                    MapName = iter.Key,
                    PlayCount = iter.Value
                };
            }).ToList();
            await _FavoriteMapDb.UpdateList(favMaps, cancel);

            return true;
        }

        /// <summary>
        ///     build a membership dictionary of a clan
        /// </summary>
        /// <param name="entry"></param>
        /// <param name="cancel"></param>
        /// <returns></returns>
        private async Task<(Dictionary<long, BarClanMember>, Dictionary<string, int>)> BuildMembership(
            BarClanMemberUpdateQueueEntry entry, CancellationToken cancel
        ) {

            Dictionary<long, BarClanMember> members = [];
            Dictionary<string, int> mapsPlayed = [];

            List<BarMatchPlayer> players = [];
            foreach (long userID in entry.UserIDs) {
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
                    members.Add(userID, member);
                }

                List<BarMatchPlayer> userPlayers = await _PlayerDb.GetByUserID(userID, cancel);

                Dictionary<string, BarMatch> matches = (await _MatchRepository.GetByIDs(userPlayers.Select(iter => iter.GameID).Distinct(), cancel))
                    .ToDictionary(iter => iter.ID);

                Dictionary<byte, int> gamemodesPlayed = [];

                foreach (BarMatchPlayer p in userPlayers) {
                    List<BarMatchPlayer> matchPlayers = await _PlayerDb.GetByGameID(p.GameID, cancel);

                    BarMatchPlayer? userMatchPlayer = matchPlayers.FirstOrDefault(iter => iter.UserID == userID);
                    if (userMatchPlayer == null) {
                        _Logger.LogWarning($"user was in a game but doesn't have a BarMatchPlayer? [gameID={p.GameID}] [userID={userID}]");
                        continue;
                    }

                    BarMatch? match = matches.GetValueOrDefault(p.GameID);
                    if (match != null && match.StartTime < member.Joined) {
                        member.Joined = match.StartTime;
                    }

                    if (match != null) {
                        gamemodesPlayed[match.Gamemode] = gamemodesPlayed.GetValueOrDefault(match.Gamemode) + 1;
                        mapsPlayed[match.Map] = mapsPlayed.GetValueOrDefault(match.Map) + 1;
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

                        if (match?.Gamemode == BarGamemode.DUEL || matchPlayer.AllyTeamID == userMatchPlayer.AllyTeamID) {
                            member.Certainity += 1;
                            gameWithClan = true;
                        }
                    }

                    if (gameWithClan == true) {
                        member.GamesWithClan += 1;

                        if (match != null) {
                            gamemodesPlayed[match.Gamemode] = gamemodesPlayed.GetValueOrDefault(match.Gamemode) + 1;
                            mapsPlayed[match.Map] = mapsPlayed.GetValueOrDefault(match.Map) + 1;
                        }
                    }

                    member.GamesPlayed += 1;
                }

                member.FavoriteGamemode = gamemodesPlayed.OrderByDescending(iter => iter.Value).FirstOrDefault().Key;
            }

            return (members, mapsPlayed);
        }

    }
}
