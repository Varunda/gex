using gex.Common.Code;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace gex.Tests.Code {

    [TestClass]
    public class ClanNameExtractorTest {

        [DataTestMethod]
        [DataRow("[TAG]alice", "TAG")]
        [DataRow("TAG_alice", "TAG")]
        [DataRow("TAG__alice", "TAG")]
        [DataRow("[TAG]__alice", "TAG")]
        [DataRow("[TAG_B]alice", "TAG_B")]
        [DataRow("[TAG]alice_beth", "TAG")]
        [DataRow("T_alice", null)]
        [DataRow("T_alice", null)]
        [DataRow("T_alice", null)]
        [DataRow("TAGalice", null)]
        [DataRow("[T]alice", null)]
        [DataRow("T_alice", null)]
        public void Test_ExtractName(string input, string? tag) {
            Assert.AreEqual(tag, ClanNameExtractor.GetClanName(input));
        }

    }
}
