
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

    public static getClan(clanId: string): Promise<Loading<ApiBarClan>> {
        return BarClanApi.get().readSingle(`/api/clan/${clanId}?includeMembers=true&includeUsers=true&includeFavoriteMaps=true`, ApiBarClan.parse);
    }

}