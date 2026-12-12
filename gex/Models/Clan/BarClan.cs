using Dapper.ColumnMapper;
using gex.Common.Code;
using System;

namespace gex.Models.Clan {

    [DapperColumnsMapped]
    public class BarClan {

        [ColumnMapping("id")]
        public string ID { get; set; } = "";

        [ColumnMapping("tag")]
        public string Tag { get; set; } = "";

        [ColumnMapping("last_updated")]
        public DateTime LastUpdated { get; set; }

        /// <summary>
        ///     does this clan meet the certainity threshold to be considered a clan?
        /// </summary>
        [ColumnMapping("visible")]
        public bool Visible { get; set; }

        /// <summary>
        ///     will this clan be forced to be visible, even if below threshold?
        /// </summary>
        [ColumnMapping("force_visible")]
        public bool ForceVisible { get; set; }

        [ColumnMapping("certainity")]
        public double Certainity { get; set; }

        [ColumnMapping("founded")]
        public DateTime Founded { get; set; } 

        /// <summary>
        ///     how many players above a certainty threshold have this name
        /// </summary>
        [ColumnMapping("player_count")]
        public int PlayerCount { get; set; }

        /// <summary>
        ///     median skill of the players in this clan. uses the highest skill of the gamemode
        /// </summary>
        [ColumnMapping("median_skill")]
        public double MedianSkill { get; set; }

        [ColumnMapping("favorite_gamemode")]
        public byte FavoriteGamemode { get; set; }

        [ColumnMapping("favorite_map")]
        public string FavoriteMap { get; set; } = "";

    }
}
