
export class BarClan {
    public id: string = "";
    public tag: string = "";
    public lastUpdated: Date = new Date();
    public visible: boolean = true;
    public forceVisible: boolean = false;
    public certainity: number = 0;
    public founded: Date = new Date();
    public playerCount: number = 0;
    public activePlayers: number = 0;
    public medianSkill: number = 0;
    public rank: number = 0;
    public gamesTogether: number = 0;
    public favoriteGamemode: number = 0;
    public favoriteMap: string = "";

    public static parse(elem: any): BarClan {
        return {
            ...elem,
            lastUpdated: new Date(elem.lastUpdated),
            founded: new Date(elem.founded)
        };
    }
}