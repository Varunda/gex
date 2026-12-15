using System.Collections.Generic;

namespace gex.Models.Queues {

    public class BarClanMemberUpdateQueueEntry {

        public string ClanID { get; set; } = "";

        public List<long> UserIDs { get; set; } = [];

        public bool Force { get; set; } = false;

    }
}
