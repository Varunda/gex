using Dapper.ColumnMapper;
using gex.Common.Code;
using System;

namespace gex.Models.Clan {

    [DapperColumnsMapped]
    public class BarClanActivityEntry {

        [ColumnMapping("clan_id")]
        public string ClanID { get; set; } = "";

        [ColumnMapping("timestamp")]
        public DateTime Timestamp { get; set; }

        /// <summary>
        ///     0 is sunday
        /// </summary>
        [ColumnMapping("day_of_week")]
        public int DayOfWeek { get; set; }

        [ColumnMapping("hour_0")]
        public int Hour0 { get; set; }

        [ColumnMapping("hour_2")]
        public int Hour1 { get; set; }

        [ColumnMapping("hour_2")]
        public int Hour2 { get; set; }

        [ColumnMapping("hour_3")]
        public int Hour3 { get; set; }

        [ColumnMapping("hour_4")]
        public int Hour4 { get; set; }

        [ColumnMapping("hour_5")]
        public int Hour5 { get; set; }

        [ColumnMapping("hour_6")]
        public int Hour6 { get; set; }

        [ColumnMapping("hour_7")]
        public int Hour7 { get; set; }

        [ColumnMapping("hour_8")]
        public int Hour8 { get; set; }

        [ColumnMapping("hour_9")]
        public int Hour9 { get; set; }

        [ColumnMapping("hour_10")]
        public int Hour10 { get; set; }

        [ColumnMapping("hour_11")]
        public int Hour11 { get; set; }

        [ColumnMapping("hour_12")]
        public int Hour12 { get; set; }

        [ColumnMapping("hour_13")]
        public int Hour13 { get; set; }

        [ColumnMapping("hour_14")]
        public int Hour14 { get; set; }

        [ColumnMapping("hour_15")]
        public int Hour15 { get; set; }

        [ColumnMapping("hour_16")]
        public int Hour16 { get; set; }

        [ColumnMapping("hour_17")]
        public int Hour17 { get; set; }

        [ColumnMapping("hour_18")]
        public int Hour18 { get; set; }

        [ColumnMapping("hour_19")]
        public int Hour19 { get; set; }

        [ColumnMapping("hour_20")]
        public int Hour20 { get; set; }

        [ColumnMapping("hour_21")]
        public int Hour21 { get; set; }

        [ColumnMapping("hour_22")]
        public int Hour22 { get; set; }

        [ColumnMapping("hour_23")]
        public int Hour23 { get; set; }

    }
}
