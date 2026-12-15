using gex.Common.Models.User;
using gex.Models.Clan;
using System;
using System.Collections.Generic;

namespace gex.Models.Api {

    public class ApiBarClan {

        public DateTime FirstGexMatch { get; set; }

        public BarClan Clan { get; set; } = new();

        public List<BarClanMember> Members { get; set; } = [];

        public List<BarUser> MemberUsers { get; set; } = [];

        public List<BarClanFavoriteMap> FavoriteMaps { get; set; } = [];

        public List<BarClanActivityEntry> Activity { get; set; } = [];

        public List<BarClanMatch> Matches { get; set; } = [];

        public List<BarClan> MatchOpposingClans { get; set; } = [];

    }
}
