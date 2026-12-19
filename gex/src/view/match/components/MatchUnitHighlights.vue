<template>
    <div>
        <collapsible header-text="Unit highlights" :show="true" size-class="h2" bg-color="bg-light">
            <div class="d-flex flex-wrap mb-4 justify-content-center" style="gap: 1rem;">

                <unit-highlight :list="stats.killsList"></unit-highlight>

                <unit-highlight :list="stats.damageTakenList"></unit-highlight>

                <unit-highlight :list="stats.distanceList"></unit-highlight>

                <unit-highlight :list="stats.highestDpmList"></unit-highlight>
            </div>
        </collapsible>
    </div>
</template>

<style>

    .max-width {
        max-width: calc(100vw - (var(--bs-gutter-x) * 0.5)) !important;
    }

    .img-map-parent {
        max-width: 100vw;
        white-space: nowrap;
        overflow: hidden;
    }

    .img-overlay {
        width: 500px;
        height: 130px;
        position: absolute;
        background: #000a;
        /*
        background: linear-gradient(to right, #0008, var(--bs-body-bg));
        */
        z-index: 1;
    }

    .img-overlay-player {
        width: 360px;
        height: 114px;
        position: absolute;
        background: #000a;
        background: linear-gradient(to right, var(--bs-body-bg), #0008);
        z-index: 1;
    }

    .img-overlay-armada {
        background-color: #487edb44;
    }

    .img-overlay-cortex {
        background-color: #b93d3244;
    }

</style>

<script lang="ts">
    import Vue, { PropType } from "vue";

    import { BarMatch } from "model/BarMatch";
    import { GameOutput } from "model/GameOutput";
    import { GameEventExtraStatsUpdate } from "model/GameEventExtraStatsUpdate";
    import { BarMatchTeam } from "model/BarMatchTeam";
    import { MatchPool } from "model/MatchPool";
    import { MatchPoolEntry } from "model/MatchPoolEntry";
    import { GameEventUnitDef } from "model/GameEventUnitDef";
    import { BarMatchPlayer } from "model/BarMatchPlayer";

    import Collapsible from "components/Collapsible.vue";
    import UnitPic from "components/app/UnitPic.vue";
    import ToggleButton from "components/ToggleButton";

    import { UnitPositionFrame } from "view/match/compute/UnitPositionFrame";

    import CompactUtils from "util/Compact";
    import { MapUtil } from "util/MapUtil";
    import LocaleUtil from "util/Locale";
    import TimeUtils from "util/Time";

    class UnitInstance {
        public unitID: number = 0;
        public defName: string = "";
        public statName: string = "";
        public statHeader: string = "";

        public unitName: string = "";
        public value: number = 0;
        public valueDisplay: string = "";

        public gameID: string = "";
        public map: string = "";
        public player: string = "";
        public playerColor: string = "";
    }


    const UnitHighlight = Vue.extend({
        props: {
            list: { type: Array as PropType<UnitInstance[]>, required: true }
        },

        components: {
            UnitPic
        },

        computed: {
            key: function(): UnitInstance {
                return this.list.at(0) ?? new UnitInstance();
            },

            rest: function(): UnitInstance[] {
                return this.list.slice(1);
            }
        },

        template: `
            <div class="mb-1 text-start" style="height: 130px; width: 500px;">
                <div class="img-overlay max-width" :style="{ 'background-color': key.playerColor + '22', 'border': '1px solid ' + key.playerColor }"></div>

                <div style="z-index: 10; position: relative; top: 50%; transform: translateY(-50%); left: 20px;">
                    <unit-pic :name="key.defName" :size="96" class="corner-img me-2"></unit-pic>

                    <div class="d-inline-flex flex-column align-items-start text-outline" style="vertical-align: top; max-width: calc(100% - 80px - 20px - 1rem);">
                        <h4 class="mb-0 text-outline2">
                            {{ key.statHeader }}
                        </h4>

                        <div>
                            <span :style=" { 'color' : key.playerColor }">{{ key.player }}</span>'s 
                            {{ key.unitName }}
                            {{ key.valueDisplay }}
                        </div>

                        <div>
                            <div v-for="iter in rest">
                                <small>
                                    <span :style=" { 'color' : iter.playerColor }" class="text-outline">{{ iter.player }}</span>'s 
                                    {{ iter.unitName }} - {{ iter.valueDisplay }}
                                </small>
                            </div>
                        </div>
                    </div>
                </div>
            </div>
        `
    });

    export const MatchUnitHightlights = Vue.extend({
        props: {
            match: { type: Object as PropType<BarMatch>, required: true },
            output: {type: Object as PropType<GameOutput>, required: true }
        },

        data: function() {
            return {
                stats: {
                    fun: [] as UnitInstance[],

                    killsList: [] as UnitInstance[],
                    damageTakenList: [] as UnitInstance[],
                    distanceList: [] as UnitInstance[],
                    highestDpmList: [] as UnitInstance[],

                    kills: new UnitInstance() as UnitInstance,
                    damageTaken: new UnitInstance() as UnitInstance,
                    distance: new UnitInstance() as UnitInstance,
                    highestDpm: new UnitInstance() as UnitInstance,
                },

            }
        },

        mounted: function(): void {
            this.makeFunStats();
        },

        methods: {
            mapBackground: function(map: string): any {
                return {
                    "background": `url("/image-proxy/MapNameBackground?map=${map}&size=texture-thumb")`
                };
            },

            mapNameWithoutVersion: function(name: string): string {
                return MapUtil.getNameNameWithoutVersion(name);
            },

            makeFunStats: function(): void {
                const killsMap: Map<string, UnitInstance> = new Map();
                const posMap: Map<string, UnitInstance> = new Map();
                const dmgTakenMap: Map<string, UnitInstance> = new Map();
                const dmgPerMinMap: Map<string, UnitInstance> = new Map();

                const createdAtMap: Map<string, number> = new Map();
                const killedMap: Map<string, number> = new Map();
                const damageMap: Map<string, number> = new Map();

                const match: BarMatch = this.match;

                const unitToDefMap: Map<string, number> = new Map();
                for (const made of this.output.unitsCreated) {
                    const key: string = `${this.output.gameID}-${made.unitID}`;
                    unitToDefMap.set(key, made.definitionID);
                    createdAtMap.set(key, made.frame);
                }

                for (const killed of this.output.unitsKilled) {
                    const key: string = `${this.output.gameID}-${killed.unitID}`;
                    killedMap.set(key, killed.frame);
                }

                for (const unit of this.output.unitDamage) {
                    const key: string = `${this.output.gameID}-${unit.unitID}`;
                    damageMap.set(key, unit.damageDealt);
                }

                for (const killed of this.output.unitsKilled) {
                    if (killed.attackerTeam == null || killed.attackerDefinitionID == null || killed.attackerID == null) {
                        continue;
                    }

                    const key: string = `${this.output.gameID}-${killed.attackerID}`;
                    const def: GameEventUnitDef | undefined = this.output.unitDefinitions.get(killed.attackerDefinitionID);

                    const player: BarMatchPlayer | undefined = match.players.find(iter => iter.teamID == killed.attackerTeam);
                    const team: BarMatchTeam | undefined = match.teams.find(iter => iter.teamID == killed.attackerTeam);

                    const inst: UnitInstance = killsMap.get(key) ?? {
                        unitID: killed.attackerID,
                        defName: def?.definitionName ?? `<no def ${killed.attackerDefinitionID}>`,
                        statHeader: "Most kills",
                        unitName: def?.name ?? `<no name ${killed.attackerDefinitionID}>`,
                        statName: "killed",
                        value: 0,
                        valueDisplay: "0",
                        gameID: killed.gameID,
                        player: player?.username ?? `<missing team ${killed.attackerTeam}>`,
                        playerColor: team?.hexColor ?? "#000000",
                        map: match.map
                    };

                    ++inst.value;

                    killsMap.set(key, inst);
                }

                const unitPositions: UnitPositionFrame[] = UnitPositionFrame.compute(match, this.output);

                const prevPos: Map<string, UnitPositionFrame> = new Map();
                for (const pos of unitPositions) {
                    const key: string = `${this.output.gameID}-${pos.unitID}`;

                    const prevFrame: UnitPositionFrame | undefined = prevPos.get(key);
                    if (prevFrame == undefined) {
                        prevPos.set(key, pos);
                        continue;
                    }

                    const defID: number | undefined = unitToDefMap.get(key);
                    if (defID == undefined) {
                        continue;
                    }

                    const def: GameEventUnitDef | undefined = this.output.unitDefinitions.get(defID);
                    if (def?.definitionName == "armcom" || def?.definitionName == "corcom" || def?.definitionName == "legcom") {
                        continue;
                    }

                    const inst: UnitInstance = posMap.get(key) ?? {
                        unitID: pos.unitID,
                        defName: def?.definitionName ?? `<no def ${defID}>`,
                        statName: "Furthest traveled",
                        statHeader: "Furthest traveled",
                        unitName: def?.name ?? `<no def ${defID}>`,
                        value: 0,
                        valueDisplay: "0",
                        gameID: match.id,
                        player: match.players.find(iter => iter.teamID == pos.teamID)?.username ?? `<missing team ${pos.teamID}>`,
                        playerColor: match.teams.find(iter => iter.teamID == pos.teamID)?.hexColor ?? "#000000",
                        map: match.map
                    };

                    const dist: number = Math.sqrt(Math.pow(prevFrame.x - pos.x, 2) + Math.pow(prevFrame.z - pos.z, 2));
                    inst.value += dist;
                    prevPos.set(key, pos);

                    posMap.set(key, inst);
                }

                for (const unit of this.output.unitDamage) {
                    const key: string = `${this.output.gameID}-${unit.unitID}`;
                    const def: GameEventUnitDef | undefined = this.output.unitDefinitions.get(unit.definitionID);

                    const inst: UnitInstance = dmgTakenMap.get(key) ?? {
                        unitID: unit.unitID,
                        defName: def?.definitionName ?? `<no def ${unit.definitionID}>`,
                        statHeader: "Most damage taken",
                        unitName: def?.name ?? `<no name ${unit.definitionID}>`,
                        statName: "tanked",
                        value: 0,
                        valueDisplay: "0",
                        gameID: unit.gameID,
                        player: match.players.find(iter => iter.teamID == unit.teamID)?.username ?? `<missing team ${unit.teamID}>`,
                        playerColor: match.teams.find(iter => iter.teamID == unit.teamID)?.hexColor ?? "#000000",
                        map: match.map
                    };

                    inst.value = unit.damageTaken;

                    dmgTakenMap.set(key, inst);

                    const createdAtFrame: number | undefined = createdAtMap.get(key);
                    const killedAtFrame: number | undefined = killedMap.get(key);

                    if (createdAtFrame == undefined || killedAtFrame == undefined) {
                        continue;
                    }

                    const lifespan: number = (killedAtFrame - createdAtFrame) / 30 / 60;
                    const dmgDealtInst: UnitInstance = {
                        unitID: unit.unitID,
                        defName: def?.definitionName ?? `<no def ${unit.definitionID}>`,
                        statHeader: "Highest damage per minute",
                        unitName: def?.name ?? `<no name ${unit.definitionID}>`,
                        statName: "dealt",
                        value: unit.damageDealt / lifespan,
                        valueDisplay: `${CompactUtils.compact(unit.damageDealt)} dmg in ${TimeUtils.duration(lifespan * 60)}`,
                        gameID: unit.gameID,
                        player: match.players.find(iter => iter.teamID == unit.teamID)?.username ?? `<missing team ${unit.teamID}>`,
                        playerColor: match.teams.find(iter => iter.teamID == unit.teamID)?.hexColor ?? "#000000",
                        map: match.map
                    };

                    // ignore corbw (shuriken), as the dmg dealt isn't correctly capped
                    if (lifespan > 0.5 && dmgDealtInst.defName != "corbw") {
                        dmgPerMinMap.set(key, dmgDealtInst);
                    }
                }

                this.stats.killsList = Array.from(killsMap.values()).sort((a, b) => {
                    return b.value - a.value;
                }).slice(0, 3).map(iter => {
                    iter.valueDisplay = `killed ${iter.value} units`;
                    return iter;
                });
                this.stats.kills = this.stats.killsList.at(0) ?? new UnitInstance();

                this.stats.distanceList = Array.from(posMap.values()).sort((a, b) => {
                    return b.value - a.value;
                }).slice(0, 3).map(iter => {
                    iter.valueDisplay = `traveled ${CompactUtils.compact(iter.value)} elmos`;
                    return iter;
                });
                this.stats.distance = this.stats.distanceList.at(0) ?? new UnitInstance();

                this.stats.damageTakenList = Array.from(dmgTakenMap.values()).sort((a, b) => {
                    return b.value - a.value;
                }).slice(0, 3).map(iter => {
                    iter.valueDisplay = `took ${CompactUtils.compact(iter.value)} damage`;
                    return iter;
                });
                this.stats.damageTaken = this.stats.damageTakenList.at(0) ?? new UnitInstance();

                this.stats.highestDpmList = Array.from(dmgPerMinMap.values()).sort((a, b) => {
                    return b.value - a.value;
                }).slice(0, 3).map(iter => {
                    return iter;
                });
                this.stats.highestDpm = this.stats.highestDpmList.at(0) ?? new UnitInstance();
            },

        },

        components: {
            Collapsible, UnitPic, UnitHighlight
        }
    });
    export default MatchUnitHightlights;
</script>