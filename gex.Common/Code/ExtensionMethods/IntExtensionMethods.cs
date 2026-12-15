using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace gex.Common.Code.ExtensionMethods {

    public static class IntExtensionMethods {

        public static string GetOrdinal(this int num) {
            string number = num.ToString();
            if (number.EndsWith("11")) {
                return "th";
            }
            if (number.EndsWith("12")) {
                return "th";
            }
            if (number.EndsWith("13")) {
                return "th";
            }
            if (number.EndsWith("1")) {
                return "st";
            }
            if (number.EndsWith("2")) {
                return "nd";
            }
            if (number.EndsWith("3")) {
                return "rd";
            }
            return "th";
        }

    }
}
