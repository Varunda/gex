using gex.Common.Code.Constants;
using gex.Common.Models;
using gex.Common.Models.Map;
using gex.Common.Services.Repository;
using gex.Models.Clan;
using gex.Services.Db.Clan;
using gex.Services.ImageGenerator;
using gex.Tests.Util;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Tests.Services.ImageGenerator {

    [TestClass]
    public class ClanEmbedImageGeneratorTest {

        private static ILogger<ClanEmbedImageGeneratorTest> _Logger = new TestLogger<ClanEmbedImageGeneratorTest>();

        private static ServiceProvider? _ServiceProvier = null;
        private static async Task<(ClanEmbedImageGenerator, ServiceProvider)> _Get() {
            if (_ServiceProvier == null) {
                ServiceCollection services = await Service.Standard();
                services.AddSingleton<ClanEmbedImageGenerator>();
                services.AddImageGenerators();
                _ServiceProvier = services.BuildServiceProvider();
            }

            return (_ServiceProvier.GetRequiredService<ClanEmbedImageGenerator>(), _ServiceProvier);
        }


        [ClassInitialize]
        public static async Task Init(TestContext ctx) {
            TestLogger.DisableOutput = true;
            (ClanEmbedImageGenerator gen, ServiceProvider svs) = await _Get();

            BarClanDb clanDb = svs.GetRequiredService<BarClanDb>();

            await clanDb.Upsert(new BarClan() {
                ID = "tag",
                Tag = "TAG",
                ActivePlayers = 67,
                PlayerCount = 112,
                Certainity = 50,
                FavoriteGamemode = BarGamemode.LARGE_TEAM,
                FavoriteMap = "Rosetta 1.4.4",
                MedianSkill = 67,
                Visible = true,
            }, ctx.CancellationTokenSource.Token);
            await clanDb.UpdateRankings(ctx.CancellationTokenSource.Token);

            BarMapRepository mapRepo = svs.GetRequiredService<BarMapRepository>();
            await mapRepo.Upsert(new BarMap() {
                Name = "Rosetta 1.4.4",
                FileName = "rosetta_1.4.4"
            }, ctx.CancellationTokenSource.Token);

            TestLogger.DisableOutput = false;
        }

        [TestMethod]
        public async Task Test_Generate() {
            (ClanEmbedImageGenerator gen, ServiceProvider svs) = await _Get();

            using CancellationTokenSource cts = new(TimeSpan.FromSeconds(10));
            Result<byte[], string> ms = await gen.Generate("tag", cts.Token);
            Assert.IsTrue(ms.IsOk, $"error: {ms.Error}");

            string path = Path.Join(Directory.CreateTempSubdirectory().FullName, "tag.png");

            using FileStream fs = File.OpenWrite(path);
            await fs.WriteAsync(ms.Value);
            _Logger.LogInformation($"wrote to {path}");
        }

    }
}
