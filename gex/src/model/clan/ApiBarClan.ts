import { BarUser, BasicBarUser } from "model/BarUser";
import { BarClan } from "./BarClan";
import { BarClanMember } from "./BarClanMember";
import { BarClanFavoriteMap } from "./BarClanFavoriteMap";
import { BarClanActivityEntry } from "./BarClanActivityEntry";
import { BarClanMatch } from "./BarClanMatch";

export class ApiBarClan {
    public firstGexMatch: Date = new Date();
    public clan: BarClan = new BarClan();
    public members: BarClanMember[] = [];
    public memberUsers: BasicBarUser[] = [];
    public favoriteMaps: BarClanFavoriteMap[] = [];
    public activity: BarClanActivityEntry[] = [];
    public matches: BarClanMatch[] = [];
    public matchOpposingClans: BarClan[] = [];

    public static parse(elem: any): ApiBarClan {
        return {
            firstGexMatch: new Date(elem.firstGexMatch),
            clan: BarClan.parse(elem.clan),
            members: elem.members.map((iter: any) => BarClanMember.parse(iter)),
            memberUsers: elem.memberUsers.map((iter: any) => BasicBarUser.parse(iter)),
            favoriteMaps: (elem.favoriteMaps.map((iter: any) => BarClanFavoriteMap.parse(iter)) as BarClanFavoriteMap[]).sort((a, b) => b.playCount - a.playCount),
            activity: (elem.activity.map((iter: any) => BarClanActivityEntry.parse(iter)) as BarClanActivityEntry[]).sort((a, b) => a.dayOfWeek - b.dayOfWeek),
            matches: (elem.matches.map((iter: any) => BarClanMatch.parse(iter))),
            matchOpposingClans: (elem.matchOpposingClans.map((iter: any) => BarClan.parse(iter))),
        };
    }

}