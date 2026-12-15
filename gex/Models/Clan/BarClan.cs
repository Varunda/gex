using Dapper.ColumnMapper;
using gex.Common.Code;
using System;

namespace gex.Models.Clan {

    [DapperColumnsMapped]
    public class BarClan {

        /// <summary>
        ///     lower cased tag
        /// </summary>
        [ColumnMapping("id")]
        public string ID { get; set; } = "";

        /// <summary>
        ///     tag used. if multiple tags are used, this is the most common tag variation among all members
        /// </summary>
        [ColumnMapping("tag")]
        public string Tag { get; set; } = "";

        /// <summary>
        ///     when this data was last updated
        /// </summary>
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

        /// <summary>
        ///     how certain gex is that this clan is real and exists. this is NOT a percentage
        /// </summary>
        [ColumnMapping("certainity")]
        public double Certainity { get; set; }

        /// <summary>
        ///     when the first clan match took place
        /// </summary>
        [ColumnMapping("founded")]
        public DateTime Founded { get; set; } 

        /// <summary>
        ///     how many players above a certainty threshold have this name
        /// </summary>
        [ColumnMapping("player_count")]
        public int PlayerCount { get; set; }

        /// <summary>
        ///     how many players have played a game with another clan member within the last 30 days
        /// </summary>
        [ColumnMapping("active_players")]
        public int ActivePlayers { get; set; }

        /// <summary>
        ///     median skill of the players in this clan. uses the highest skill of the gamemode
        /// </summary>
        [ColumnMapping("median_skill")]
        public double MedianSkill { get; set; }

        /// <summary>
        ///     rank of the clan, based on median skill
        /// </summary>
        [ColumnMapping("rank")]
        public int Rank { get; set; }

        /// <summary>
        ///     how many games in total this clan has had together
        /// </summary>
        [ColumnMapping("games_together")]
        public int GamesTogether { get; set; }

        /// <summary>
        ///     the most common gamemode this clan plays
        /// </summary>
        [ColumnMapping("favorite_gamemode")]
        public byte FavoriteGamemode { get; set; }

        /// <summary>
        ///     the most played map for a clan. <see cref="BarClanFavoriteMap"/> contains more entries, this is just the top one
        /// </summary>
        [ColumnMapping("favorite_map")]
        public string FavoriteMap { get; set; } = "";

    }
}
