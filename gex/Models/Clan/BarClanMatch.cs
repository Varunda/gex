using Dapper.ColumnMapper;
using gex.Common.Code;
using System;
using System.Collections.Generic;

namespace gex.Models.Clan {

    [DapperColumnsMapped]
    public class BarClanMatch {

        [ColumnMapping("clan_id")]
        public string ClanID { get; set; } = "";

        [ColumnMapping("game_id")]
        public string GameID { get; set; } = "";

        [ColumnMapping("map")]
        public string Map { get; set; } = "";

        [ColumnMapping("start_time")]
        public DateTime StartTime { get; set; }

        [ColumnMapping("gamemode")]
        public byte Gamemode { get; set; }

        [ColumnMapping("won")]
        public bool Won { get; set; }

        [ColumnMapping("member_ids")]
        public List<long> MemberIDs { get; set; } = [];

        [ColumnMapping("opponent_clans")]
        public List<string> OpponentClans { get; set; } = [];

    }
}
