
<template>
    <div>
        <h2 class="wt-header-no-border">
            Overview
        </h2>

        <div class="d-flex flex-wrap">
            <div class="flex-grow-1 flex-basis-0 d-flex flex-wrap" style="gap: 2rem;">
                <div class="info-card">
                    <div class="text-nowrap">
                        <h2 class="d-inline-block">Clan games</h2>
                        <info-hover text="Games where members played with clan member in a team game, or against in a duel or FFA"></info-hover>
                    </div>

                    <h3>
                        {{ clan.clan.gamesTogether | locale() }}
                    </h3>
                </div>

                <div class="info-card">
                    <div>
                        <h2 class="d-inline-block">
                            Win rate
                        </h2>
                        <info-hover text="Duels are not counted for the win/loss statistics, as a member will always win a duel between two clan members"></info-hover>
                    </div>

                    <h3>
                        {{ totalWins / (totalWins + totalLosses) * 100 | locale(0) }}%
                        (<span style="color: var(--bs-success-text-emphasis)">{{ totalWins }}</span> /
                        <span style="color: var(--bs-danger-text-emphasis)">{{ totalLosses }}</span>)
                    </h3>
                </div>

                <div class="info-card">
                    <div class="text-nowrap">
                        <h2 class="d-inline-block">
                            Rank
                        </h2>
                        <info-hover text="Rank is based on the median skill of each clan member's highest rated gamemode"></info-hover>
                    </div>

                    <h3>
                        {{ clan.clan.rank | ordinal }} /
                        {{ clan.clan.medianSkill | locale(2) }}
                    </h3>
                </div>

                <div class="info-card">
                    <div class="text-nowrap">
                        <h2 class="d-inline-block">
                            First seen
                        </h2>
                        <info-hover :text="'Gex only has games after ' + gexFirstGame + ', so this clan may have formed before this time'"></info-hover>
                    </div>

                    <h3>
                        <span :title="clan.clan.founded | moment">
                            {{ clan.clan.founded | timeAgoRelative }}
                        </span>
                    </h3>
                </div>

                <div class="info-card">
                    <div class="text-nowrap">
                        <h2 class="d-inline-block">
                            Active players
                        </h2>
                        <info-hover text="How many players have played a game with another clan member within the last 30 days"></info-hover>
                    </div>

                    <h3>
                        {{ clan.clan.activePlayers | locale(0) }}
                    </h3>
                </div>

                <div class="info-card">
                    <h2>
                        Total players
                    </h2>

                    <h3>
                        {{ clan.clan.playerCount | locale(0) }}
                    </h3>
                </div>
            </div>

            <div>
                <div v-if="topMaps.length == 0">
                    No maps played
                </div>

                <div v-else>
                    <div class="d-none2 d-lg-block2">
                        <h3 class="text-center border-bottom pb-1">
                            Favorite maps
                        </h3>

                        <div v-for="map in topMaps" :key="map.mapName" class="mb-2 img-parent">
                            <div class="img-overlay max-width"></div>

                            <div class="position-absolute max-width img-map-parent" style="z-index: 0; font-size: 0">
                                <div :style="mapBackground(map.mapName)" class="img-map-side img-map-left"></div>
                                <div :style="mapBackground(map.mapName)" class="img-map-center"></div>
                                <div :style="mapBackground(map.mapName)" class="img-map-side img-map-right"></div>
                            </div>

                            <div style="z-index: 10; position: relative; top: 50%; transform: translateY(-50%); left: 20px;">
                                <img :src="'/image-proxy/MapNameBackground?map=' + map.mapName + '&size=texture-thumb'" width="50" height="50" class="d-inline corner-img me-2"/>

                                <div class="d-inline-flex flex-column align-items-start text-outline" style="vertical-align: top;">
                                    <h4 class="mb-0">
                                        <a :href="'/mapname/' + map.mapName" class="text-white" style="text-decoration: none;">
                                            {{ map.mapName }}
                                        </a>
                                    </h4>

                                    <span>
                                        {{ map.playCount }} plays
                                        ({{ map.playCount / Math.max(1, clan.clan.gamesTogether) * 100 | locale(0) }}%)
                                        -
                                        <span v-if="map.winCount > 0 || map.lossCount > 0">
                                            <span>
                                                WR {{ map.winCount / (map.lossCount + map.winCount) * 100 | locale(0) }}%
                                            </span>

                                            (<span style="color: var(--bs-success-text-emphasis)">{{ map.winCount }}</span> /
                                            <span style="color: var(--bs-danger-text-emphasis)">{{ map.lossCount }}</span>)
                                        </span>
                                        <span v-else title="Win rate not available for this map" class="text-muted">
                                            --
                                        </span>
                                    </span>
                                </div>
                            </div>
                        </div>
                    </div>

                    <small>
                        <a href="javascript:void(0);" @click="changeTab('maps')">
                            View more<span class="ph ph-caret-right"></span>
                        </a>
                    </small>
                </div>
            </div>
        </div>

        <div class="text-muted mb-3">
            Last updated: 
            <span :title="clan.clan.lastUpdated | moment">
                {{ clan.clan.lastUpdated | timeAgo }} ago
            </span>
        </div>

        <div>
            <div class="mb-5">
                <h3 class="wt-header">
                    Matches
                </h3>

                <div class="d-flex flex-wrap" style="gap: 2rem">
                    <div class="flex-grow-1 flex-basis-0">
                        <h4 class="text-center border-bottom pb-1">
                            Clan rivals
                        </h4>

                        <div v-for="matchup in clanMatchups.slice(0, 6)" :key="matchup.clanID" class="mb-1 pb-1 border-bottom">
                            <div>
                                <span>
                                    <a :href="'/clan/' + matchup.clanID" target="_blank" ref="nofollow">{{ matchup.tag }}</a>
                                </span>
                                - {{ matchup.wins + matchup.losses }} matches
                            </div>

                            <div>
                                WR {{ matchup.wins / (matchup.wins + matchup.losses) * 100 | locale(0) }}%

                                (<span class="text-win">{{ matchup.wins }}</span>
                                /
                                <span class="text-loss">{{ matchup.losses }}</span>)
                            </div>
                        </div>

                        <small>
                            <a href="javascript:void(0);" @click="changeTab('matchups')">
                                View more<span class="ph ph-caret-right"></span>
                            </a>
                        </small>
                    </div>

                    <div class="flex-grow-1 flex-basis-0">
                        <h4 class="text-center border-bottom pb-1">
                            Common groups
                        </h4>

                        <div v-for="pairing in clanPairings.slice(0, 6)" :key="pairing.key" class="mb-2 pb-1 border-bottom">
                            <div style="max-width: unset" class="member-list join-plus">
                                <span v-for="user in pairing.members" :key="user.userID">
                                    <a :href="'/user/' + user.userID" target="_blank" ref="nofollow">{{ user.username }}</a><wbr>
                                </span>
                            </div>

                            <div>
                                WR {{ pairing.wins / pairing.plays * 100 | locale(0) }}%
                                (<span class="text-win">{{ pairing.wins }}</span>
                                /
                                <span class="text-loss">{{ pairing.losses }}</span>)
                            </div>
                        </div>

                        <small>
                            <a href="javascript:void(0);" @click="changeTab('groups')">
                                View more<span class="ph ph-caret-right"></span>
                            </a>
                        </small>
                    </div>

                    <div class="flex-grow-1 flex-basis-0">
                        <h4 class="text-center border-bottom pb-1">
                            Recent matches
                        </h4>

                        <div v-for="match in expandedMatches.slice(0, 6)" :key="match.gameID" class="img-parent mb-1" style="--height: 50px; --width: 380px;">

                            <div class="img-overlay max-width"></div>

                            <div class="position-absolute max-width img-map-parent" style="z-index: 0; font-size: 0">
                                <div :style="mapBackground(match.map)" class="img-map-side img-map-left"></div>
                                <div :style="mapBackground(match.map)" class="img-map-center"></div>
                                <div :style="mapBackground(match.map)" class="img-map-side img-map-right"></div>
                            </div>

                            <div style="z-index: 10; position: relative; top: 50%; transform: translateY(-50%); left: 12px;">
                                <div style="width: 46px; height: 46px;" class="d-inline"></div>

                                <div class="d-inline-flex flex-column align-items-start" style="vertical-align: top;">
                                    <a :href="'/match/' + match.gameID" target="_blank" ref="nofollow" style="text-decoration: none; color: unset;">
                                        <div class="fs-5 text-outline text-truncate" style="line-height: 1; max-width: 300px;">
                                            <span :title="match.startTime | moment">
                                                {{ match.startTime | timeAgoRelative }}
                                            </span>
                                            /
                                            {{ match.map | mapName }}
                                        </div>

                                        <span class="text-outline">
                                            <span v-if="match.won" class="text-win">
                                                Won
                                            </span>
                                            <span v-else class="text-loss">
                                                Loss
                                            </span>

                                            <span v-if="match.opposingClans.length > 0">
                                                vs
                                                <span v-for="clan in match.opposingClans" :key="clan.id">
                                                    {{ clan.tag }}
                                                </span>
                                            </span>
                                        </span>
                                    </a>
                                </div>
                            </div>

                        </div>

                        <small>
                            <a href="javascript:void(0);" @click="changeTab('matches')">
                                View more<span class="ph ph-caret-right"></span>
                            </a>
                        </small>
                    </div>
                </div>
            </div>
        </div>

        <!-- activity -->
        <div class="mb-5">
            <h3 class="wt-header">
                Activity
            </h3>

            <div class="d-flex justify-content-center">
                <div class="flex-grow-0 bg-danger"></div>
                <div id="chart-activity" style="position: sticky" class="d-inline-block"></div>
                <div class="flex-grow-0 bg-warning"></div>
            </div>

            <div class="text-muted text-center">
                Activity 
                <span v-if="options.useLocal == true">
                    converted to local timezone ({{ localTimezone }})
                </span>
                <span v-else>
                    is shown in UTC
                </span>
            </div>

            <toggle-button class="btn-sm" v-model="options.useLocal">
                Convert to {{ localTimezone }}
            </toggle-button>

            <toggle-button class="btn-sm" v-model="options.showActivityTable">
                Show table
            </toggle-button>

            <table v-if="options.showActivityTable == true" class="table table-hover table-sm text-center">
                <tr>
                    <td></td>
                    <td v-for="(time, index) in times" :key="index">
                        {{ time }}
                    </td>
                </tr>

                <tr v-for="(day, index) in days" :key="index">
                    <td>{{ day }}</td>

                    <td>{{ clan.activity[index].hour0 }}</td>
                    <td>{{ clan.activity[index].hour1 }}</td>
                    <td>{{ clan.activity[index].hour2 }}</td>
                    <td>{{ clan.activity[index].hour3 }}</td>
                    <td>{{ clan.activity[index].hour4 }}</td>
                    <td>{{ clan.activity[index].hour5 }}</td>
                    <td>{{ clan.activity[index].hour6 }}</td>
                    <td>{{ clan.activity[index].hour7 }}</td>
                    <td>{{ clan.activity[index].hour8 }}</td>
                    <td>{{ clan.activity[index].hour9 }}</td>
                    <td>{{ clan.activity[index].hour10 }}</td>
                    <td>{{ clan.activity[index].hour11 }}</td>
                    <td>{{ clan.activity[index].hour12 }}</td>
                    <td>{{ clan.activity[index].hour13 }}</td>
                    <td>{{ clan.activity[index].hour14 }}</td>
                    <td>{{ clan.activity[index].hour15 }}</td>
                    <td>{{ clan.activity[index].hour16 }}</td>
                    <td>{{ clan.activity[index].hour17 }}</td>
                    <td>{{ clan.activity[index].hour18 }}</td>
                    <td>{{ clan.activity[index].hour19 }}</td>
                    <td>{{ clan.activity[index].hour20 }}</td>
                    <td>{{ clan.activity[index].hour21 }}</td>
                    <td>{{ clan.activity[index].hour22 }}</td>
                    <td>{{ clan.activity[index].hour23 }}</td>
                </tr>
            </table>

        </div>
    </div>

</template>

<style>
    .chart-tooltip {
        background-color: var(--bs-body-bg);
        border: solid 2px;
        border-radius: 5px;
        padding: 5px;
        position: absolute;
        display: block;
        word-wrap: break-word;
    }

    .tick {
        font-family: 'Atkinson Hyperlegible';
        font-size: 12px;
    }

    /* from: https://stackoverflow.com/a/61913549 by Temani Afif */
    .corner-img {
        --s: 8px; /* size on corner */
        --t: 1px; /* thickness of border */
        --g: 0px; /* gap between border//image */
        
        padding: calc(var(--g) + var(--t));
        outline: var(--t) solid var(--bs-white); /* color here */
        outline-offset: calc(-1*var(--t));
        mask:
            conic-gradient(at var(--s) var(--s),#0000 75%,#000 0)
            0 0/calc(100% - var(--s)) calc(100% - var(--s)),
            conic-gradient(#000 0 0) content-box;
    }

    .img-parent {
        --height: 74px;
        --width: 434px;

        height: var(--height);
        width: var(--width);
    }

    .max-width {
        max-width: calc(100vw - (var(--bs-gutter-x) * 0.5)) !important;
    }

    .img-map-parent {
        max-width: 100vw;
        white-space: nowrap;
        overflow: hidden;
    }

    .img-overlay {
        width: var(--width);
        height: var(--height);
        position: absolute;
        background: #0005;
        background: linear-gradient(to right, #0005, var(--bs-body-bg));
        z-index: 1;
    }

    .img-map-side {
        display: inline-block;
        width: calc(var(--width) * (124 / 434));
        /*width: 124px;*/
        height: var(--height);
        transform: scaleX(-1);
        background-repeat: no-repeat !important;
        background-size: 150% !important;
    }

    .img-map-left {
        background-position: left calc(var(--width) * (-36 / 434)) !important;
        /*background-position: left -36px !important;*/
    }

    .img-map-center {
        display: inline-block;
        width: calc(var(--width) * (186 / 434));
        /*width: 186px;*/
        height: var(--height);
        background-position: center calc(var(--width) * (-36 / 434)) !important;
        /*background-position: center -36px !important;*/
        background-size: cover !important;
        background-repeat: no-repeat !important;
    }

    .img-map-right {
        background-position: right calc(var(--width) * (-36 / 434)) !important;
        /*background-position: right -36px !important;*/
    }

    .info-card {
        flex-grow: 1;
        flex-basis: 0;
        text-align: center;
        min-width: 30%;
    }

    .info-card > h2 {
        white-space: nowrap;
    }

    .info-card > h3 {
        white-space: nowrap;
    }

</style>

<script lang="ts">
    import Vue, { PropType } from "vue";

    import { Loadable, Loading } from "Loading";
    import Toaster from "Toaster";

    import { BarClan } from "model/clan/BarClan";
    import { ApiBarClan } from "model/clan/ApiBarClan";
    import { BarClanFavoriteMap } from "model/clan/BarClanFavoriteMap";
    import { BasicBarUser } from "model/BarUser";
    import { BarClanMatch } from "model/clan/BarClanMatch";
    import { BarClanMember } from "model/clan/BarClanMember";
    import { BarClanActivityEntry } from "model/clan/BarClanActivityEntry";

    import { BarClanApi } from "api/BarClanApi";

    import InfoHover from "components/InfoHover.vue";
    import ToggleButton from "components/ToggleButton";
    import ATable, { ABody, AFilter, AFooter, AHeader, ACol } from "components/ATable";

    import AccountUtil from "util/Account";
    import TimeUtils from "util/Time";
    import ColorUtils, { RGB } from "util/Color";

    import "filters/MomentFilter";
    import "filters/TimeAgoFilter";
    import "filters/TimeAgoRelativeFilter";
    import "filters/LocaleFilter";
    import "filters/BarGamemodeFilter";
    import "filters/OrdinalFilter";
    import "filters/MapNameFilter";

    import * as d3 from "d3";
    import * as luxon from "luxon";

    import { BarClanMatchView, ClanMatchup, ClanPairing, Common } from "../common";

    export const ClanOverview = Vue.extend({
        props: {
            clan: { type: Object as PropType<ApiBarClan>, required: true }
        },

        data: function() {
            return {
                times: [] as string[],
                days: [] as string[],

                adjustedActivity: [] as BarClanActivityEntry[],

                options: {
                    useLocal: true as boolean,
                    showActivityTable: false as boolean
                },
            }
        },

        mounted: function(): void {
            this.$nextTick(() => {
                this.makeAdjustedClanActivity();
                this.makeActivityGraph();
            });
        },

        methods: {

            changeTab: function(tab: string): void {
                this.$emit("change-tab", tab);
            },

            mapBackground: function(map: string): any {
                return {
                    "background": `url("/image-proxy/MapNameBackground?map=${map}&size=texture-thumb")`
                };
            },

            makeAdjustedClanActivity: function(): void {
                const map: Map<number, Map<number, number>> = new Map();
                map.set(0, new Map());
                map.set(1, new Map());
                map.set(2, new Map());
                map.set(3, new Map());
                map.set(4, new Map());
                map.set(5, new Map());
                map.set(6, new Map());

                for (const entry of this.clan.activity) {
                    for (let i = 0; i < 24; ++i) {
                        const lx: luxon.DateTime = luxon.DateTime.fromJSDate(new Date(Date.UTC(2021, 5, entry.dayOfWeek, i))); //.toUTC();

                        const dayMap: Map<number, number> = map.get(lx.weekday - 1)!;
                        dayMap.set(lx.hour, ((entry as any)[`hour` + i] as unknown as number));
                        //console.log(`ClanOverview> w${entry.dayOfWeek} h${i} -> w${lx.weekday - 1} h${lx.hour}`);
                    }
                }

                this.adjustedActivity = [
                    new BarClanActivityEntry(),
                    new BarClanActivityEntry(),
                    new BarClanActivityEntry(),
                    new BarClanActivityEntry(),
                    new BarClanActivityEntry(),
                    new BarClanActivityEntry(),
                    new BarClanActivityEntry(),
                ];

                for (let i = 0; i < this.adjustedActivity.length; ++i) {
                    this.adjustedActivity[i].dayOfWeek = i;

                    const day: Map<number, number> | undefined = map.get(i);
                    if (day == undefined) {
                        throw `ClanOverview> missing day of week ${i}`;
                    }

                    this.adjustedActivity[i].hour0 = day.get(0) ?? 0;
                    this.adjustedActivity[i].hour1 = day.get(1) ?? 0;
                    this.adjustedActivity[i].hour2 = day.get(2) ?? 0;
                    this.adjustedActivity[i].hour3 = day.get(3) ?? 0;
                    this.adjustedActivity[i].hour4 = day.get(4) ?? 0;
                    this.adjustedActivity[i].hour5 = day.get(5) ?? 0;
                    this.adjustedActivity[i].hour6 = day.get(6) ?? 0;
                    this.adjustedActivity[i].hour7 = day.get(7) ?? 0;
                    this.adjustedActivity[i].hour8 = day.get(8) ?? 0;
                    this.adjustedActivity[i].hour9 = day.get(9) ?? 0;
                    this.adjustedActivity[i].hour10 = day.get(10) ?? 0;
                    this.adjustedActivity[i].hour11 = day.get(11) ?? 0;
                    this.adjustedActivity[i].hour12 = day.get(12) ?? 0;
                    this.adjustedActivity[i].hour13 = day.get(13) ?? 0;
                    this.adjustedActivity[i].hour14 = day.get(14) ?? 0;
                    this.adjustedActivity[i].hour15 = day.get(15) ?? 0;
                    this.adjustedActivity[i].hour16 = day.get(16) ?? 0;
                    this.adjustedActivity[i].hour17 = day.get(17) ?? 0;
                    this.adjustedActivity[i].hour18 = day.get(18) ?? 0;
                    this.adjustedActivity[i].hour19 = day.get(19) ?? 0;
                    this.adjustedActivity[i].hour20 = day.get(20) ?? 0;
                    this.adjustedActivity[i].hour21 = day.get(21) ?? 0;
                    this.adjustedActivity[i].hour22 = day.get(22) ?? 0;
                    this.adjustedActivity[i].hour23 = day.get(23) ?? 0;
                }
            },

            makeActivityGraph: function(): void {

                // remove any old graph
                d3.select("#chart-activity")
                    .selectAll("*")
                    .remove();

                const margin = { top: 20, right: 0, bottom: 20, left: 40 };
                const width = 920 - margin.left - margin.right;
                const height = 340 - margin.top - margin.bottom;

                const calendar = new Intl.DateTimeFormat(undefined, { weekday: "short" });
                this.days = [...Array(7).keys()].map(iter => {
                    return calendar.format(new Date(Date.UTC(2021, 5, iter)))
                });

                const timeCalendar = new Intl.DateTimeFormat(undefined, { hour: "numeric" });
                this.times = [...Array(24).keys()].map(iter => {
                    if (this.options.useLocal == true) {
                        return timeCalendar.format(new Date(2026, 1, 12, iter));
                    } else {
                        return `${iter}`;
                    }
                });

                const svg = d3.select("#chart-activity")
                    .append("svg")
                    .attr("width", width + margin.left + margin.right)
                    .attr("height", height + margin.top + margin.bottom)
                    .append("g")
                    .attr("transform", "translate(" + margin.left + "," + margin.top + ")");

                const startRgb: RGB = { red: 43, green: 48, blue: 53 }; // --bs-body-bg
                const endRgb: RGB = { red: 248, green: 249, blue: 250 };
                const colorScale = d3.scaleSequential((value: number): string => {
                    return ColorUtils.rgbToString(ColorUtils.colorGradient(value, startRgb, endRgb));
                });

                const x = d3.scaleBand()
                    .range([0, width])
                    .domain(this.times)
                    .padding(0.05);

                svg.append("g")
                    .attr("transform", `translate(0, ${height})`)
                    .call(d3.axisBottom(x));

                const y = d3.scaleBand()
                    .range([0, height])
                    .domain(this.days)
                    .padding(0.05);
                
                svg.append("g")
                    .call(d3.axisLeft(y));

                const tooltip = d3.select("#chart-activity")
                    .append("div")
                    .style("opacity", 0)
                    .attr("class", "chart-tooltip");

                const data: { x: number, y: number, value: number}[] = [];

                const dataset: BarClanActivityEntry[] = this.options.useLocal
                    ? this.adjustedActivity
                    : this.clan.activity;

                for (const day of dataset) {
                    data.push({ x: 0, y: day.dayOfWeek, value: day.hour0 });
                    data.push({ x: 1, y: day.dayOfWeek, value: day.hour1 });
                    data.push({ x: 2, y: day.dayOfWeek, value: day.hour2 });
                    data.push({ x: 3, y: day.dayOfWeek, value: day.hour3 });
                    data.push({ x: 4, y: day.dayOfWeek, value: day.hour4 });
                    data.push({ x: 5, y: day.dayOfWeek, value: day.hour5 });
                    data.push({ x: 6, y: day.dayOfWeek, value: day.hour6 });
                    data.push({ x: 7, y: day.dayOfWeek, value: day.hour7 });
                    data.push({ x: 8, y: day.dayOfWeek, value: day.hour8 });
                    data.push({ x: 9, y: day.dayOfWeek, value: day.hour9 });
                    data.push({ x: 10, y: day.dayOfWeek, value: day.hour10 });
                    data.push({ x: 11, y: day.dayOfWeek, value: day.hour11 });
                    data.push({ x: 12, y: day.dayOfWeek, value: day.hour12 });
                    data.push({ x: 13, y: day.dayOfWeek, value: day.hour13 });
                    data.push({ x: 14, y: day.dayOfWeek, value: day.hour14 });
                    data.push({ x: 15, y: day.dayOfWeek, value: day.hour15 });
                    data.push({ x: 16, y: day.dayOfWeek, value: day.hour16 });
                    data.push({ x: 17, y: day.dayOfWeek, value: day.hour17 });
                    data.push({ x: 18, y: day.dayOfWeek, value: day.hour18 });
                    data.push({ x: 19, y: day.dayOfWeek, value: day.hour19 });
                    data.push({ x: 20, y: day.dayOfWeek, value: day.hour20 });
                    data.push({ x: 21, y: day.dayOfWeek, value: day.hour21 });
                    data.push({ x: 22, y: day.dayOfWeek, value: day.hour22 });
                    data.push({ x: 23, y: day.dayOfWeek, value: day.hour23 });
                }

                // pull out max which is used to scale each value on the color
                const max: number = Math.max(
                    ...dataset.map(iter => {
                        return [
                            iter.hour0, iter.hour1, iter.hour2, iter.hour3, iter.hour4, iter.hour5,
                            iter.hour6, iter.hour7, iter.hour8, iter.hour9, iter.hour10, iter.hour11,
                            iter.hour12, iter.hour13, iter.hour14, iter.hour15, iter.hour16, iter.hour17,
                            iter.hour18, iter.hour19, iter.hour20, iter.hour21, iter.hour22, iter.hour23,
                        ];
                    }).reduce((acc, iter) => { acc.push(...iter); return acc }, [])
                );

                svg.selectAll()
                    .data(data, (d) => {
                        if (d == undefined) {
                            return "undef";
                        }

                        return `${d.x}-${d.y}`;
                    })
                    .enter()
                    .append("rect")
                    .attr("x", (d) => { return x(this.times[d.x]); })
                    .attr("y", (d) => { return y(this.days[d.y]); })
                    .attr("width", x.bandwidth())
                    .attr("height", y.bandwidth())
                    .style("fill", (d) => { return colorScale(d.value / max); })
                    .on("mouseover", (ev) => { tooltip.style("opacity", 1); })
                    .on("mousemove", (ev, d) => {
                        tooltip
                            .html(`${this.days[d.y]} at ${this.times[d.x]} ${this.options.useLocal ? this.localTimezone : "UTC"}: ${d.value} games`)
                            .style("left", `${ev.offsetX + 4}px`)
                            .style("top", `${ev.offsetY + 4}px`);
                    })
                    .on("mouseleave", (ev) => { tooltip.style("opacity", 0); });
            },
        },

        computed: {

            localTimezone: function(): string {
                return TimeUtils.format(new Date(), "ZZZZ");
            },

            topMaps: function(): BarClanFavoriteMap[] {
                return this.clan.favoriteMaps.slice(0, 3);
            },

            favoriteMaps: function(): Loading<BarClanFavoriteMap[]> {
                return Loadable.loaded(this.clan.favoriteMaps);
            },

            totalWins: function(): number {
                return this.clan.favoriteMaps.reduce((acc, iter) => acc += iter.winCount, 0);
            },

            totalLosses: function(): number {
                return this.clan.favoriteMaps.reduce((acc, iter) => acc += iter.lossCount, 0);
            },

            expandedMatches: function(): BarClanMatchView[] {
                const memberUsers: BasicBarUser[] = this.clan.memberUsers;
                const opposingClans: BarClan[] = this.clan.matchOpposingClans;

                return this.clan.matches.map(iter => {
                    return {
                        ...iter,
                        memberUsers: memberUsers.filter(i => iter.memberIDs.indexOf(i.userID) > -1),
                        opposingClans: opposingClans.filter(i => iter.opponentClans.indexOf(i.id) > -1)
                    }
                });
            },

            clanMatchups: function(): ClanMatchup[] {
                return Common.clanMatchups(this.clan);
            },

            clanPairings: function(): ClanPairing[] {
                return Common.getPairings(this.clan);
            },

            gexFirstGame: function(): string {
                return TimeUtils.format(this.clan.firstGexMatch, "yyyy-MM-dd");
            },
        },

        watch: {
            "options.useLocal": function(): void {
                this.makeActivityGraph();
            }
        },

        components: {
            ToggleButton,
            InfoHover,
            ATable, AHeader, ABody, AFooter, AFilter, ACol,
        }
    });
    export default ClanOverview;

</script>