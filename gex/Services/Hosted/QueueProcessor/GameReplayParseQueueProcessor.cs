using gex.Common.Code;
using gex.Common.Code.Constants;
using gex.Common.Models;
using gex.Common.Models.Bar;
using gex.Common.Models.Match;
using gex.Common.Models.Options;
using gex.Common.Services.Db.Match;
using gex.Common.Services.Parser;
using gex.Common.Services.Repositories;
using gex.Common.Services.Repository;
using gex.Common.Services.Repository.Match;
using gex.Models.Clan;
using gex.Models.Options;
using gex.Models.Queues;
using gex.Services.Db;
using gex.Services.Db.Bar;
using gex.Services.Db.Clan;
using gex.Services.Db.Match;
using gex.Services.Db.UserStats;
using gex.Services.Queues;
using gex.Services.Repositories;
using gex.Services.Util;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenSkillSharp.Util;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Services.Hosted.QueueProcessor {

    public class GameReplayParseQueueProcessor : BaseQueueProcessor<GameReplayParseQueueEntry> {

        private readonly BarMatchRepository _MatchRepository;
        private readonly BarReplayDb _ReplayDb;
        private readonly IBarMatchAllyTeamDb _MatchAllyTeamDb;
        private readonly BarMatchTeamRepository _MatchTeamRepository;
        private readonly IBarMatchSpectatorDb _MatchSpectatorDb;
        private readonly IBarMatchChatMessageDb _MatchChatMessageDb;
        private readonly BarMatchPlayerRepository _PlayerRepository;
        private readonly BarMatchPriorityCalculator _PriorityCalculator;
        private readonly BarDemofileResultProcessor _ResultProcessor;
        private readonly IBarMatchTeamDeathDb _TeamDeathDb;
        private readonly IBarMatchPlayerLeftDb _PlayerLeftDb;
        private readonly IBarMatchTextPingDb _TextPingDb;
        private readonly IBarMatchPlayerWidgetDb _PlayerWidgetDb;
        private readonly BarMatchProcessingRepository _ProcessingRepository;
        private readonly BarDemofileParser _Parser;
        private readonly BarClanDiscoveryRepository _ClanDiscoveryRepository;
        private readonly BarClanMemberDb _ClanMemberDb;

        private readonly BaseQueue<HeadlessRunQueueEntry> _HeadlessRunQueue;
        private readonly BaseQueue<MapStatUpdateQueueEntry> _MapStatUpdateQueue;
        private readonly BaseQueue<UserMapStatUpdateQueueEntry> _UserMapStatUpdateQueue;
        private readonly BaseQueue<UserFactionStatUpdateQueueEntry> _FactionStatUpdateQueue;
        private readonly BaseQueue<MatchProcessingWebhookQueueEntry> _WebhookQueue;
        private readonly BaseQueue<BarClanMemberUpdateQueueEntry> _ClanUpdateQueue;
        private readonly BarTweakEntryNeedsUpdateDb _TweakNeedsUpdateDb;

        private readonly IOptions<FileStorageOptions> _Options;
        private readonly IOptions<FocusPlayerModeOptions> _FocusUserOptions;
        private readonly IOptions<InstanceOptions> _InstanceOptions;

        public GameReplayParseQueueProcessor(ILoggerFactory factory,
            BaseQueue<GameReplayParseQueueEntry> queue, ServiceHealthMonitor serviceHealthMonitor,
            BarMatchProcessingRepository processingRepository, IOptions<FileStorageOptions> options,
            BarDemofileParser parser, BaseQueue<HeadlessRunQueueEntry> headlessRunQueue,
            BarMatchRepository matchRepository, IBarMatchAllyTeamDb matchAllyTeamDb,
            IBarMatchSpectatorDb matchSpectatorDb, IBarMatchChatMessageDb matchChatMessageDb,
            BarMatchPlayerRepository playerRepository, BarReplayDb replayDb,
            BaseQueue<UserMapStatUpdateQueueEntry> userMapStatUpdateQueue,
            BaseQueue<UserFactionStatUpdateQueueEntry> factionStatUpdateQueue, BarMatchPriorityCalculator priorityCalculator,
            BarDemofileResultProcessor resultProcessor, BaseQueue<MapStatUpdateQueueEntry> mapStatUpdateQueue,
            IBarMatchTeamDeathDb teamDeathDb, IBarMatchPlayerLeftDb playerLeftDb,
            IBarMatchTextPingDb textPingDb, IOptions<FocusPlayerModeOptions> focusUserOptions,
            BaseQueue<MatchProcessingWebhookQueueEntry> webhookQueue, IOptions<InstanceOptions> instanceOptions,
            BarMatchTeamRepository matchTeamRepository, IBarMatchPlayerWidgetDb playerWidgetDb,
            BarTweakEntryNeedsUpdateDb tweakNeedsUpdateDb, BaseQueue<BarClanMemberUpdateQueueEntry> clanUpdateQueue,
            BarClanDiscoveryRepository clanDiscoveryRepository, BarClanMemberDb clanMemberDb)
        : base("game_replay_parse_queue", factory, queue, serviceHealthMonitor) {

            _ProcessingRepository = processingRepository;
            _Options = options;
            _Parser = parser;
            _HeadlessRunQueue = headlessRunQueue;
            _MatchRepository = matchRepository;
            _MatchAllyTeamDb = matchAllyTeamDb;
            _MatchSpectatorDb = matchSpectatorDb;
            _MatchChatMessageDb = matchChatMessageDb;
            _PlayerRepository = playerRepository;
            _ReplayDb = replayDb;
            _UserMapStatUpdateQueue = userMapStatUpdateQueue;
            _FactionStatUpdateQueue = factionStatUpdateQueue;
            _PriorityCalculator = priorityCalculator;
            _ResultProcessor = resultProcessor;
            _MapStatUpdateQueue = mapStatUpdateQueue;
            _TeamDeathDb = teamDeathDb;
            _PlayerLeftDb = playerLeftDb;
            _TextPingDb = textPingDb;
            _FocusUserOptions = focusUserOptions;
            _WebhookQueue = webhookQueue;
            _InstanceOptions = instanceOptions;
            _MatchTeamRepository = matchTeamRepository;
            _PlayerWidgetDb = playerWidgetDb;
            _TweakNeedsUpdateDb = tweakNeedsUpdateDb;
            _ClanUpdateQueue = clanUpdateQueue;
            _ClanDiscoveryRepository = clanDiscoveryRepository;
            _ClanMemberDb = clanMemberDb;
        }

        protected override async Task<bool> _ProcessQueueEntry(GameReplayParseQueueEntry entry, CancellationToken cancel) {

            _Logger.LogInformation($"parsing game replay [gameID={entry.GameID}]");
            Stopwatch timer = Stopwatch.StartNew();

            BarReplay? replay = await _ReplayDb.GetByID(entry.GameID);
            if (replay == null) {
                _Logger.LogError($"cannot parse replay file, replay is missing from DB [gameID={entry.GameID}]");
                return false;
            }

            Stopwatch stepTimer = Stopwatch.StartNew();

            bool runHeadless = entry.ForceForward;

            short priority = -1;

            BarMatch? existingMatch = await _MatchRepository.GetByID(entry.GameID, cancel);
            if (existingMatch != null && entry.Force == false) {
                _Logger.LogInformation($"replay file already parsed [gameID={entry.GameID}]");

                List<BarMatchPlayer> players = await _PlayerRepository.GetByGameID(entry.GameID, cancel);
                runHeadless |= players.Count <= 6;
            } else {
                string replayPath = Path.Join(_Options.Value.ReplayLocation, replay.FileName);
                if (File.Exists(replayPath) == false) {
                    _Logger.LogError($"missing replay file [gameID={entry.GameID}] [path={replayPath}]");
                    return false;
                }

                FileInfo fi = new(replayPath);
                if (fi.Length > 1024 * 1024 * 64) {
                    _Logger.LogWarning($"demo file is much larger than expected, refusing to parse this [size={fi.Length}] [path={replayPath}]");
                    return false;
                }

                _Logger.LogDebug($"opening game replay [gameID={entry.GameID}] [path={replayPath}]");
                byte[] file = await File.ReadAllBytesAsync(replayPath, cancel);

                Result<BarMatch, string> match = await _Parser.Parse(replay.FileName, file, new DemofileParserOptions() {
                    IncludeMapDraws = true,
                }, cancel);
                long parseReplayMs = stepTimer.ElapsedMilliseconds; stepTimer.Restart();

                _Logger.LogDebug($"parsed replay file into match [ID={entry.GameID}]");

                if (match.IsOk == false) {
                    _Logger.LogError($"failed to parse replay data: {match.Error}");
                    return false;
                }

                // only delete old data if the demofile was parsed correctly
                if (entry.Force == true) {
                    Stopwatch delTimer = Stopwatch.StartNew();
                    _Logger.LogInformation($"deleting database data due to forced run [gameID={entry.GameID}]");
                    await _MatchAllyTeamDb.DeleteByGameID(entry.GameID);
                    await _PlayerRepository.DeleteByGameID(entry.GameID);
                    await _MatchSpectatorDb.DeleteByGameID(entry.GameID);
                    await _MatchChatMessageDb.DeleteByGameID(entry.GameID);
                    await _TeamDeathDb.DeleteByGameID(entry.GameID);
                    await _MatchTeamRepository.DeleteByGameID(entry.GameID);
                    await _PlayerLeftDb.DeleteByGameID(entry.GameID);
                    await _TextPingDb.DeleteByGameID(entry.GameID);
                    await _PlayerWidgetDb.DeleteByGameID(entry.GameID, cancel);
                    await _MatchRepository.Delete(entry.GameID);
                    _Logger.LogDebug($"deleted previous game data [gameID={entry.GameID}] [timer={delTimer.ElapsedMilliseconds}ms]");
                }

                BarMatch parsed = match.Value;
                if (parsed.MapName == "") {
                    parsed.MapName = replay.MapName;
                }

                await _ResultProcessor.Process(parsed, cancel);
                priority = await _PriorityCalculator.Calculate(parsed, cancel);
                runHeadless |= (priority == -1);

                // if focus user mode is active, ensure only matches with the focused user are included
                if (_FocusUserOptions.Value.Enabled == true) {
                    BarMatchPlayer? found = parsed.Players.FirstOrDefault(iter => _FocusUserOptions.Value.UserIDs.Contains(iter.UserID));
                    if (found == null && entry.Force == false) {
                        _Logger.LogWarning($"parsed a game that does not contain a focused user? [gameID={parsed.ID}]");
                        Debug.Fail("why did this game get parsed?");
                    }

                    // put all games of focused users into the priority queue
                    runHeadless = false;
                    priority = 2; // not at 1 so people users can still prio if needed
                }

                if (entry.SkipStatUpdates == false) {
                    _MapStatUpdateQueue.Queue(new MapStatUpdateQueueEntry() {
                        MapFilename = parsed.MapName
                    });

                    foreach (BarMatchPlayer player in parsed.Players) {
                        _UserMapStatUpdateQueue.Queue(new UserMapStatUpdateQueueEntry() {
                            UserID = player.UserID,
                            Map = parsed.Map,
                            Gamemode = parsed.Gamemode
                        });

                        BarMatchTeam? team = parsed.Teams.FirstOrDefault(iter => iter.TeamID == player.TeamID);
                        if (team != null) {
                            _FactionStatUpdateQueue.Queue(new UserFactionStatUpdateQueueEntry() {
                                UserID = player.UserID,
                                Faction = BarFaction.GetId(team.Faction),
                                Gamemode = parsed.Gamemode
                            });
                        }
                    }

                    try {
                        await _TweakNeedsUpdateDb.Upsert(new Models.Bar.BarTweakEntryNeedsUpdate() {
                            Day = parsed.StartTime.Date,
                            LastDirtied = DateTime.UtcNow
                        }, cancel);
                    } catch (Exception ex) {
                        _Logger.LogError(ex, $"failed to upsert tweak needs update [day={parsed.StartTime.Date:u}] [gameID={parsed.ID}]");
                    }
                }

                if (entry.SkipClanUpdate == false) {
                    List<BarClanDiscoveryEntry> discs = await _ClanDiscoveryRepository.GetEntries(cancel);

                    foreach (BarMatchPlayer player in parsed.Players) {
                        string? clanTag = ClanNameExtractor.GetClanName(player.Name)?.ToLower();
                        if (clanTag != null) {
                            List<long> userIDs = discs.Where(iter => iter.Tag.ToLower() == clanTag)
                                .Select(iter => iter.UserID).ToList();

                            if (userIDs.Count > 0) {
                                _ClanUpdateQueue.Queue(new BarClanMemberUpdateQueueEntry() {
                                    ClanID = clanTag,
                                    UserIDs = userIDs
                                });
                            }
                        } else {
                            await _ClanMemberDb.DeleteByUserID(player.UserID, cancel);
                        }
                    }
                }
            }

            BarMatchProcessing processing = await _ProcessingRepository.GetByGameID(entry.GameID, cancel)
                ?? throw new Exception($"missing expected {nameof(BarMatchProcessing)} {entry.GameID}");

            processing.Priority = priority;
            processing.ReplayParsed = DateTime.UtcNow;
            processing.ReplayParsedMs = (int)timer.ElapsedMilliseconds;
            await _ProcessingRepository.Upsert(processing);

            if (_InstanceOptions.Value.EnableWebhooks == true && entry.SkipWebhook == false) {
                _WebhookQueue.Queue(MatchProcessingWebhookQueueEntry.Parsed(entry.GameID));
            }

            if (runHeadless && (entry.ForceForward == true || processing.ReplaySimulated == null)) {
                _Logger.LogDebug($"putting entry into headless run queue [gameID={entry.GameID}]");
                _HeadlessRunQueue.Queue(new HeadlessRunQueueEntry() {
                    GameID = entry.GameID,
                    Force = entry.Force,
                    ForceForward = entry.ForceForward
                });
            }

            return true;
        }

    }
}
