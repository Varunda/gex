using gex.Common.Code.Constants;
using gex.Common.Code.ExtensionMethods;
using gex.Common.Models;
using gex.Common.Models.Bar;
using gex.Common.Models.Map;
using gex.Common.Models.Match;
using gex.Common.Models.User;
using gex.Common.Services.Db.Match;
using gex.Common.Services.Parser;
using gex.Common.Services.Repositories;
using gex.Common.Services.Repository;
using gex.Common.Services.Repository.Match;
using gex.Models.Db;
using gex.Services.Db;
using gex.Services.Db.Match;
using gex.Services.Db.UserStats;
using gex.Services.Repositories;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Text.Json.JsonDiffPatch;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Services.Util {

    public class BarDemofileResultProcessor {

        private readonly ILogger<BarDemofileResultProcessor> _Logger;
        private readonly BarMatchRepository _MatchRepository;
        private readonly IBarMatchAllyTeamDb _MatchAllyTeamDb;
        private readonly IBarMatchSpectatorDb _MatchSpectatorDb;
        private readonly IBarMatchChatMessageDb _MatchChatMessageDb;
        private readonly BarMatchPlayerRepository _PlayerRepository;
        private readonly BarMapRepository _BarMapRepository;
        private readonly BarUserRepository _UserRepository;
        private readonly BarUserSkillDb _UserSkillDb;
        private readonly GameVersionUsageDb _GameVersionUsageDb;
        private readonly IBarMatchTeamDeathDb _TeamDeathDb;
        private readonly IBarMatchPlayerLeftDb _PlayerLeftDb;
        private readonly IBarMatchTextPingDb _TextPingDb;
        private readonly StartSpotDataRepository _StartSpotDataRepository;
        private readonly StartSpotDataParser _StartSpotDataParser;
        private readonly BarMatchTeamRepository _TeamRepository;
        private readonly IBarMatchPlayerWidgetDb _PlayerWidgetDb;
        private readonly BarMatchProcessingRepository _MatchProcessingRepository;
        private readonly BarWidgetEntryRepository _WidgetRepository;
        private readonly BarWidgetIgnoredHashRepository _IgnoredWidgetRepository;

        public BarDemofileResultProcessor(ILogger<BarDemofileResultProcessor> logger,
            BarMatchRepository matchRepository,
            IBarMatchAllyTeamDb matchAllyTeamDb, IBarMatchSpectatorDb matchSpectatorDb,
            IBarMatchChatMessageDb matchChatMessageDb, BarMatchPlayerRepository playerRepository,
            BarMapRepository barMapRepository, BarUserRepository userRepository,
            BarUserSkillDb userSkillDb, GameVersionUsageDb gameVersionUsageDb,
            IBarMatchTeamDeathDb teamDeathDb, StartSpotDataRepository startSpotDataRepository,
            StartSpotDataParser startSpotDataParser, IBarMatchPlayerLeftDb playerLeftDb,
            IBarMatchTextPingDb textPingDb, BarMatchTeamRepository teamRepository,
            BarMatchProcessingRepository matchProcessingRepository, IBarMatchPlayerWidgetDb playerWidgetDb,
            BarWidgetEntryRepository widgetRepository, BarWidgetIgnoredHashRepository ignoredWidgetRepository) {

            _Logger = logger;

            _MatchRepository = matchRepository;
            _MatchAllyTeamDb = matchAllyTeamDb;
            _MatchSpectatorDb = matchSpectatorDb;
            _MatchChatMessageDb = matchChatMessageDb;
            _PlayerRepository = playerRepository;
            _BarMapRepository = barMapRepository;
            _UserRepository = userRepository;
            _UserSkillDb = userSkillDb;
            _GameVersionUsageDb = gameVersionUsageDb;
            _TeamDeathDb = teamDeathDb;
            _StartSpotDataRepository = startSpotDataRepository;
            _StartSpotDataParser = startSpotDataParser;
            _PlayerLeftDb = playerLeftDb;
            _TextPingDb = textPingDb;
            _TeamRepository = teamRepository;
            _MatchProcessingRepository = matchProcessingRepository;
            _PlayerWidgetDb = playerWidgetDb;
            _WidgetRepository = widgetRepository;
            _IgnoredWidgetRepository = ignoredWidgetRepository;
        }

        public async Task Process(BarMatch match, CancellationToken cancel) {
            if (match.MapName == "") {
                BarMap? fileMap = await _BarMapRepository.GetByName(match.Map, cancel);
                match.MapName = fileMap?.FileName ?? "";
            }

            BarMap? map = await _BarMapRepository.GetByFileName(match.MapName, cancel);
            if (map == null) {
                _Logger.LogWarning($"missing bar map! [map={match.MapName}] [gameID={match.ID}]");
            }

            StartSpotData? startSpotData = map == null ? null : await _StartSpotDataRepository.GetLatestByMapFilename(map.FileName, cancel);
            if (startSpotData != null) {
                (bool valid, int found, int missing) = _CheckStartSpotValidity(match, startSpotData);

                if (valid == false) {
                    _Logger.LogWarning($"ignoring existing start spot data as validity check failed "
                        + $"[map={match.MapName}] [gameID={match.ID}] [found={found}] [missing={missing}]");
                    startSpotData = null;
                }
            }

            StartSpotData? newStartSpotData = null;
            JsonElement? matchStartPos = match.GameSettings.GetChild("mapmetadata_startpos");
            if (matchStartPos != null && matchStartPos.Value.ValueKind != JsonValueKind.Undefined && matchStartPos.Value.GetString() != "") {
                Result<StartSpotData, string> result = await _StartSpotDataParser.ParseB64(match.MapName, matchStartPos.Value.GetString()!, cancel);

                do {
                    if (result.IsOk == false) {
                        _Logger.LogError($"failed to parse start spot data [map={match.MapName}] [gameID={match.ID}] [error={result.Error}]");
                        break;
                    }

                    (bool valid, int found, int missing) = _CheckStartSpotValidity(match, result.Value);
                    if (valid == false) {
                        _Logger.LogWarning($"ignoring mapmetadata_startpos from match as validity check failed "
                            + $"[map={match.MapName}] [gameID={match.ID}] [found={found}] [missing={missing}]");
                        break;
                    }

                    newStartSpotData = result.Value;
                } while (false);
            }

            // pick the start spot data that'll be used for this match
            StartSpotData? pickedStartSpotData = null;
            if (startSpotData == null) {
                if (newStartSpotData != null && string.IsNullOrWhiteSpace(newStartSpotData.MapFilename) == false) {
                    newStartSpotData = await _StartSpotDataRepository.Insert(newStartSpotData, cancel);
                    _Logger.LogDebug($"inserting new start spot data due to missing [map={match.MapName}] [gameID={match.ID}] [version={newStartSpotData.Version}]");
                    Debug.Assert(newStartSpotData.Version > 0);
                }

                pickedStartSpotData = newStartSpotData;
            } else if (startSpotData != null && newStartSpotData != null) {
                if (startSpotData != newStartSpotData) {
                    JsonNode parsedNode = JsonNode.Parse(JsonSerializer.Serialize(newStartSpotData))!;
                    JsonNode existingNode = JsonNode.Parse(JsonSerializer.Serialize(startSpotData.Raw))!;

                    JsonNode? diff = existingNode.Diff(parsedNode);
                    _Logger.LogInformation($"inserting new start spot data due to change [map={match.MapName}] [diff={diff}] [gameID={match.ID}]");

                    newStartSpotData = await _StartSpotDataRepository.Insert(newStartSpotData, cancel);
                    pickedStartSpotData = newStartSpotData;
                } else {
                    pickedStartSpotData = startSpotData;
                }
            } else if (startSpotData != null && newStartSpotData == null) {
                pickedStartSpotData = startSpotData;
            } else {
                Debug.Fail($"unchecked logic state of picking which start spot data to use");
                _Logger.LogError($"unchecked logic state of picking what start spot data to use "
                    + $"[existing={startSpotData != null}] [new={newStartSpotData != null}]");
            }

            if (pickedStartSpotData != null) {
                match.StartSpotVersion = pickedStartSpotData.Version;
                _Logger.LogDebug($"selected start spot data to use for match [gameID={match.ID}] [version={match.StartSpotVersion}]");
            }

            // ally teams
            Stopwatch stepTimer = Stopwatch.StartNew();
            foreach (BarMatchAllyTeam allyTeam in match.AllyTeams) {
                await _MatchAllyTeamDb.Insert(allyTeam);
            }
            long insertAllyTeamsMs = stepTimer.ElapsedMilliseconds; stepTimer.Restart();

            // teams
            foreach (BarMatchTeam team in match.Teams) {
                if (pickedStartSpotData != null) {
                    StartSpotSideStart? startSpot = pickedStartSpotData.GetNearestStartSpot(match.AllyTeams.Count, team.StartingPosition.X, team.StartingPosition.Z);

                    team.StartSpot = startSpot?.SpawnPoint;
                    team.StartSpotLabel = startSpot?.Role;
                }

                await _TeamRepository.Insert(team, cancel);
            }
            long insertTeamsMs = stepTimer.ElapsedMilliseconds; stepTimer.Restart();

            // players
            foreach (BarMatchPlayer player in match.Players) {
                await _PlayerRepository.Insert(player);
            }
            long insertPlayersMs = stepTimer.ElapsedMilliseconds; stepTimer.Restart();

            // spectators
            foreach (BarMatchSpectator spec in match.Spectators) {
                await _MatchSpectatorDb.Insert(spec);

                if (spec.UserID != null && spec.UserIDCanBeWrong == false) {
                    await _UserRepository.Upsert(spec.UserID.Value, new BarUser() {
                        UserID = spec.UserID.Value,
                        Username = spec.Name,
                        LastUpdated = match.StartTime,
                        CountryCode = null
                    }, cancel);
                }
            }
            long insertSpecMs = stepTimer.ElapsedMilliseconds; stepTimer.Restart();

            // chat messages
            foreach (BarMatchChatMessage msg in match.ChatMessages) {
                await _MatchChatMessageDb.Insert(msg);
            }
            long insertChatMs = stepTimer.ElapsedMilliseconds; stepTimer.Restart();

            // team deaths
            foreach (BarMatchTeamDeath death in match.TeamDeaths) {
                await _TeamDeathDb.Insert(death, cancel);
            }
            long insertDeathMs = stepTimer.ElapsedMilliseconds; stepTimer.Restart();

            // player left
            foreach (BarMatchPlayerLeft left in match.PlayerLeaves) {
                await _PlayerLeftDb.Insert(left, cancel);
            }
            long insertPlayerLeftMs = stepTimer.ElapsedMilliseconds; stepTimer.Restart();

            // map draw label
            foreach (BarMatchMapDraw draw in match.MapDraws) {
                if (draw.Action != "point" || draw is not BarMatchMapDrawPoint point || point.Label == "") {
                    continue;
                }

                point.GameID = match.ID;
                await _TextPingDb.Insert(point, cancel);
            }
            long insertTextPingMs = stepTimer.ElapsedMilliseconds; stepTimer.Restart();

            List<BarWidgetIgnoredHash> ignoredWidgets = await _IgnoredWidgetRepository.GetAll(cancel);

            // widgets
            foreach (BarWidgetEntry widget in match.Widgets) {
                if (ignoredWidgets.FirstOrDefault(iter => iter.Hash == widget.Hash) != null) {
                    continue;
                }
                if (widget.Hash == "nil") {
                    continue;
                }

                await _WidgetRepository.Upsert(widget, cancel);
            }

            // player widgets
            foreach (BarMatchPlayerWidget widget in match.PlayerWidgets) {
                if (ignoredWidgets.FirstOrDefault(iter => iter.Hash == widget.Hash) != null) {
                    continue;
                }

                await _PlayerWidgetDb.Insert(widget, cancel);
            }
            long insertWidgetsMs = stepTimer.ElapsedMilliseconds; stepTimer.Restart();

            BarMatchProcessing? processing = await _MatchProcessingRepository.GetByGameID(match.ID, cancel)
                ?? throw new InvalidOperationException($"a {nameof(BarMatchProcessing)} must exist for {match.ID} at this point");

            processing.Features.Add("teams");
            processing.Features.Add("player_left");
            processing.Features.Add("text_ping");
            processing.Features.Add("player_opening_lab");
            processing.Features.Add("widget");
            await _MatchProcessingRepository.Upsert(processing);

            await _MatchRepository.Insert(match, cancel);
            long insertMatchMs = stepTimer.ElapsedMilliseconds; stepTimer.Restart();

            _Logger.LogInformation($"processed match [ID={match.ID}]"
                + $" [ally team db={insertAllyTeamsMs}ms] [player db={insertPlayersMs}ms] [spec ms={insertSpecMs}ms] [chat db={insertChatMs}ms]"
                + $" [death db={match.TeamDeaths.Count}/{insertDeathMs}ms] [text ping={insertTextPingMs}ms] [widget={insertWidgetsMs}ms]"
                + $" [match db={insertMatchMs}ms]");

            bool saidWrongSkillValues = false;
            foreach (BarMatchPlayer player in match.Players) {
                try {
                    await _UserRepository.Upsert(player.UserID, new BarUser() {
                        UserID = player.UserID,
                        Username = player.Name,
                        LastUpdated = match.StartTime,
                        CountryCode = player.CountryCode
                    }, cancel);

                    if (match.Gamemode != BarGamemode.DEFAULT && match.WrongSkillValues == false) {
                        await _UserSkillDb.Upsert(new BarUserSkill() {
                            UserID = player.UserID,
                            Gamemode = match.Gamemode,
                            Skill = player.Skill,
                            SkillUncertainty = player.SkillUncertainty,
                            LastUpdated = match.StartTime
                        }, cancel);
                    } else if (saidWrongSkillValues == false) {
                        _Logger.LogDebug($"not updating user skill due to wrong skill values [gameID={match.ID}]");
                        saidWrongSkillValues = true;
                    }
                } catch (Exception ex) {
                    _Logger.LogError(ex, $"failed to upsert user after parse [gameID={match.ID}] [userID={player.UserID}]");
                }
            }

            await _GameVersionUsageDb.Upsert(new GameVersionUsage() {
                Engine = match.Engine,
                Version = match.GameVersion,
                LastUsed = match.StartTime
            }, cancel);
        }

        /// <summary>
        ///     check if a start spot is valid for a specific match, where at least half of the players in the match
        ///     have a start spot position found from the start spot data
        /// </summary>
        /// <param name="match">match that contains the players to check the positions of</param>
        /// <param name="data">start spot data that contains the positions to ensure</param>
        /// <returns>
        ///     a tuple containing a bool and 2 ints. the bool indicates if the start spot data is valid for that
        ///     particular match, while the ints provide how many start spots were found to be valid, and how 
        ///     many were missing a valid start spot
        /// </returns>
        private (bool valid, int found, int missing) _CheckStartSpotValidity(BarMatch match, StartSpotData data) {
            int foundSpot = 0;
            int missingSpot = 0;
            foreach (BarMatchTeam team in match.Teams) {
                StartSpotSideStart? startSpot = data.GetNearestStartSpot(match.AllyTeams.Count, team.StartingPosition.X, team.StartingPosition.Z);
                if (startSpot != null) {
                    ++foundSpot;
                } else {
                    ++missingSpot;
                }
            }

            int playerCount = match.Players.Count;
            return (playerCount / 2 < foundSpot, foundSpot, missingSpot);
        }

    }
}
