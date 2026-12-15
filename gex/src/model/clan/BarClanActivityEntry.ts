
export class BarClanActivityEntry {
    public clanID: string = "";
    public dayOfWeek: number = 0;
    public timestamp: Date = new Date();

    public hour0: number = 0;
    public hour1: number = 0;
    public hour2: number = 0;
    public hour3: number = 0;
    public hour4: number = 0;
    public hour5: number = 0;
    public hour6: number = 0;
    public hour7: number = 0;
    public hour8: number = 0;
    public hour9: number = 0;
    public hour10: number = 0;
    public hour11: number = 0;
    public hour12: number = 0;
    public hour13: number = 0;
    public hour14: number = 0;
    public hour15: number = 0;
    public hour16: number = 0;
    public hour17: number = 0;
    public hour18: number = 0;
    public hour19: number = 0;
    public hour20: number = 0;
    public hour21: number = 0;
    public hour22: number = 0;
    public hour23: number = 0;

    public static parse(elem: any): BarClanActivityEntry {
        return {
            ...elem,
            timestamp: new Date(elem.timestamp)
        }

    }

}