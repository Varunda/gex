using gex.Common.Services.Repositories;
using gex.Common.Services.Repository;
using gex.Common.Services.Repository.Match;
using gex.Services.Repositories.Account;
using gex.Services.Repositories.Implementations;
using Microsoft.Extensions.DependencyInjection;

namespace gex.Services.Repositories {

    public static class IServiceCollectionExtensionMethods {

        public static void AddGexRepositories(this IServiceCollection services) {
            services.AddSingleton<BarReplayFileRepository>();
            services.AddSingleton<BarMatchRepository>();
            services.AddSingleton<BarMatchPlayerRepository>();
            services.AddSingleton<BarMapRepository>();
            services.AddSingleton<BarMatchProcessingRepository>();
            services.AddSingleton<BarMatchTeamRepository>();
            services.AddSingleton<HeadlessRunStatusRepository>();
            services.AddSingleton<BarWidgetEntryRepository>();
            services.AddSingleton<MatchTableColumnUniqueKeysRepository>();

            services.AddSingleton<AppPermissionRepository>();
            services.AddSingleton<AppGroupRepository>();
            services.AddSingleton<AppAccountGroupMembershipRepository>();
            services.AddSingleton<BarSkillLeaderboardRepository>();
            services.AddSingleton<SkillHistogramRepository>();
            services.AddSingleton<BarMapPlayCountRepository>();
            services.AddSingleton<MapStatsStartSpotRepository>();
            services.AddSingleton<TeiServerRepository>();
            services.AddSingleton<IGithubDownloadRepository, GithubDownloadRepository>();
            services.AddSingleton<BarWeaponDefinitionRepository>();
            services.AddSingleton<BarUnitRepository>();
            services.AddSingleton<BarI18nRepository>();
            services.AddSingleton<BarMoveDefinitionRepository>();
            services.AddSingleton<MatchPoolRepository>();
            services.AddSingleton<MatchPoolEntryRepository>();
            services.AddSingleton<BadGameVersionRepository>();
            services.AddSingleton<GameUnitsCreatedRepository>();
            services.AddSingleton<MapImageRepository>();
            services.AddSingleton<StartSpotDataRepository>();
            services.AddSingleton<BarMapRotationRepository>();
            services.AddSingleton<MatchProcessingWebhookRepository>();
            services.AddSingleton<GameOutputRepository>();
            services.AddSingleton<BarIconTypeRepository>();
            services.AddSingleton<BarMapDataRepository>();
            services.AddSingleton<ApmTournamentRepository>();
            services.AddSingleton<BarTweakEntryRepository>();
            services.AddSingleton<BarWidgetIgnoredHashRepository>();
            services.AddSingleton<BarClanDiscoveryRepository>();

            // user stats
            services.AddSingleton<BarUserRepository>();
            services.AddSingleton<UserUnitsMadeLeaderboardRepository>();
        }

    }
}
