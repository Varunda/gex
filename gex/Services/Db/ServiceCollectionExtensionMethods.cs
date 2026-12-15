using gex.Common.Services.Db;
using gex.Common.Services.Db.Match;
using gex.Services.Db.Account;
using gex.Services.Db.Bar;
using gex.Services.Db.Clan;
using gex.Services.Db.Event;
using gex.Services.Db.Map;
using gex.Services.Db.Match;
using gex.Services.Db.UserStats;
using Microsoft.Extensions.DependencyInjection;

namespace gex.Services.Db {

    public static class ServiceCollectionExtensionMethods {

        public static void AddDatabasesServices(this IServiceCollection services) {
            // internal
            services.AddSingleton<AppMetadataDbStore>();

            // account
            services.AddSingleton<AppAccountDbStore>();
            services.AddSingleton<AppAccountGroupMembershipDb>();
            services.AddSingleton<AppGroupDb>();
            services.AddSingleton<AppGroupPermissionDb>();

            // bar match
            services.AddSingleton<BarReplayDb>();
            services.AddSingleton<IBarMatchDb, PgBarMatchDb>();
            services.AddSingleton<IBarMatchProcessingDb, PgBarMatchProcessingDb>();
            services.AddSingleton<IBarMatchProcessingPriorityDb, PgBarMatchProcessingPriorityDb>();
            services.AddSingleton<IBarMatchTeamDb, PgBarMatchTeamDb>();
            services.AddSingleton<IBarMatchAllyTeamDb, PgBarMatchAllyTeamDb>();
            services.AddSingleton<IBarMatchPlayerDb, PgBarMatchPlayerDb>();
            services.AddSingleton<IBarMatchSpectatorDb, PgBarMatchSpectatorDb>();
            services.AddSingleton<IBarMatchChatMessageDb, PgBarMatchChatMessageDb>();
            services.AddSingleton<IBarMatchTeamDeathDb, PgBarMatchTeamDeathDb>();
            services.AddSingleton<IBarMatchPlayerLeftDb, PgBarMatchPlayerLeftDb>();
            services.AddSingleton<IBarMatchTextPingDb, PgBarMatchTextPingDb>();
            services.AddSingleton<IBarMatchPlayerWidgetDb, PgBarMatchPlayerWidgetDb>();
            services.AddSingleton<MatchTableColumnUniqueKeysDb>();

            // game event
            services.AddSingleton<GameEventUnitCreatedDb>();
            services.AddSingleton<GameEventUnitKilledDb>();
            services.AddSingleton<GameEventUnitDefDb>();
            services.AddSingleton<UnitSetToGameIdDb>();
            services.AddSingleton<GameEventTeamStatsDb>();
            services.AddSingleton<GameEventExtraStatsDb>();
            services.AddSingleton<GameEventWindUpdateDb>();
            services.AddSingleton<GameEventCommanderPositionUpdateDb>();
            services.AddSingleton<GameEventFactoryUnitCreatedDb>();
            services.AddSingleton<GameEventUnitGivenDb>();
            services.AddSingleton<GameEventUnitTakenDb>();
            services.AddSingleton<GameEventTransportLoadedDb>();
            services.AddSingleton<GameEventTransportUnloadedDb>();
            services.AddSingleton<GameEventTeamDiedDb>();
            services.AddSingleton<GameEventUnitResourcesDb>();
            services.AddSingleton<GameEventUnitDamageDb>();
            services.AddSingleton<GameEventUnitPositionDb>();
            services.AddSingleton<GameUnitsCreatedDb>();

            // user stats
            services.AddSingleton<IBarUserDb, PgBarUserDb>();
            services.AddSingleton<BarUserSkillDb>();
            services.AddSingleton<BarUserMapStatsDb>();
            services.AddSingleton<BarUserFactionStatsDb>();
            services.AddSingleton<BarUserUnitsMadeDb>();
            services.AddSingleton<UserUnitsMadeNeedsUpdateDb>();
            services.AddSingleton<UserUnitsMadeLeaderboardDb>();
            services.AddSingleton<BarUserSkillPercentileDb>();

            // map stats
            services.AddSingleton<IBarMapDb, PgBarMapDb>();
            services.AddSingleton<MapStatsDb>();
            services.AddSingleton<MapStatsStartSpotDb>();
            services.AddSingleton<MapStatsByFactionDb>();
            services.AddSingleton<MapStatsOpeningLabDb>();
            services.AddSingleton<MapDailyPlaysDb>();
            services.AddSingleton<MapStatsNeedsUpdateDb>();
            services.AddSingleton<MapStatsDailyOpeningLabDb>();
            services.AddSingleton<MapStatsDailyUnitsMadeDb>();
            services.AddSingleton<MapStatsPositionLeaderboardDb>();
            services.AddSingleton<BarMapParseCacheDb>();

            // map start spot data
            services.AddSingleton<StartSpotDataDb>();
            services.AddSingleton<StartSpotPositionDb>();
            services.AddSingleton<StartSpotConfigurationDb>();
            services.AddSingleton<StartSpotSideDb>();
            services.AddSingleton<StartSpotSideStartDb>();
            services.AddSingleton<StartSpotSideStartRoleOverrideDb>();

            // clan
            services.AddSingleton<BarClanDb>();
            services.AddSingleton<BarClanDiscoveryDb>();
            services.AddSingleton<BarClanMemberDb>();
            services.AddSingleton<BarClanFavoriteMapDb>();
            services.AddSingleton<BarClanActivityDb>();
            services.AddSingleton<BarClanMatchDb>();

            // other
            services.AddSingleton<GameVersionUsageDb>();
            services.AddSingleton<MapPriorityModDb>();
            services.AddSingleton<BarSkillLeaderboardDb>();
            services.AddSingleton<SkillHistogramDb>();
            services.AddSingleton<BarMapPlayCountDb>();
            services.AddSingleton<UnitTweakPriorityExemptionDb>();
            services.AddSingleton<DiscordSubscriptionMatchProcessedDb>();
            services.AddSingleton<DiscordBarUserLinkDb>();
            services.AddSingleton<LobbyAlertDb>();
            services.AddSingleton<MatchPoolDb>();
            services.AddSingleton<MatchPoolEntryDb>();
            services.AddSingleton<BadGameVersionDb>();
            services.AddSingleton<MapEngineUsageDb>();
            services.AddSingleton<MatchProcessingWebhookDb>();
            services.AddSingleton<BarWidgetEntryDb>();
            services.AddSingleton<BarWidgetIgnoredHashDb>();
            services.AddSingleton<BarTweakEntryDb>();
            services.AddSingleton<BarTweakEntryNeedsUpdateDb>();
        }

    }

}