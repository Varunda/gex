
import { Loading } from "Loading";
import ApiWrapper from "api/ApiWrapper";
import { ApiBarClan } from "model/clan/ApiBarClan";
import { BarClan } from "model/clan/BarClan";

export class BarClanApi extends ApiWrapper<BarClan> {
    private static _instance: BarClanApi = new BarClanApi();
    public static get(): BarClanApi { return BarClanApi._instance; }

    public static getAll(): Promise<Loading<BarClan[]>> {
        return BarClanApi.get().readList(`/api/clan`, BarClan.parse);
    }

    public static getClan(clanID: string): Promise<Loading<ApiBarClan>> {
        return BarClanApi.get().readSingle(`/api/clan/${clanID}?includeMembers=true&includeUsers=true&includeFavoriteMaps=true&includeActivity=true&matchesToInclude=10000`, ApiBarClan.parse);
    }

    public static getAllMatches(clanID: string): Promise<Loading<ApiBarClan>> {
        return BarClanApi.get().readSingle(`/api/clan/${clanID}?matchesToInclude=10000`, ApiBarClan.parse);
    }

    public static toggleForceVisible(clanID: string): Promise<Loading<void>> {
        return BarClanApi.get().post(`/api/clan/${clanID}/toggle-force-visible`);
    }

    public static queueUpdate(clanID: string): Promise<Loading<void>> {
        return BarClanApi.get().post(`/api/clan/${clanID}/queue-update`);
    }

}