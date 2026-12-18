using Microsoft.Extensions.DependencyInjection;

namespace gex.Services.ImageGenerator {

    public static class IServiceCollectionExtensionMethod {

        public static void AddImageGenerators(this IServiceCollection services) {
            services.AddSingleton<ClanEmbedImageGenerator>();
            services.AddSingleton<MatchEmbedImageGenerator>();
        }

    }
}
