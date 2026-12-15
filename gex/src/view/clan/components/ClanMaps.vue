<template>
    <div>
        <h2 class="wt-header-no-border mb-0">
            Favorite maps
        </h2>

        <a-table :entries="favoriteMaps"
            :show-filters="true"
            :default-page-size="10"
            default-sort-field="playCount" default-sort-order="desc">

            <a-col sort-field="mapName">
                <a-header>
                    <b>Map</b>
                </a-header>

                <a-filter field="mapName" type="string" method="input"
                    :conditions="[ 'contains', 'equals' ]">
                </a-filter>

                <a-body v-slot="entry">
                    <a :href="'/mapname/' + entry.mapName" target="_blank" ref="nofollow">
                        {{ entry.mapName }}
                    </a>
                </a-body>
            </a-col>

            <a-col sort-field="playCount">
                <a-header>
                    <b>Play count</b>
                </a-header>

                <a-body v-slot="entry">
                    {{ entry.playCount }}
                </a-body>
            </a-col>

            <a-col sort-field="lastPlayed">
                <a-header>
                    <b>Last played</b>
                </a-header>

                <a-body v-slot="entry">
                    <span :title="entry.lastPlayed | moment">
                        {{ entry.lastPlayed | timeAgoRelative }}
                    </span>
                </a-body>
            </a-col>

            <a-col>
                <a-header>
                    <b>View map</b>
                </a-header>

                <a-body v-slot="entry">
                    <a href="javascript:void(0)" @click="selectedMap = entry.mapName">
                        View
                    </a>
                </a-body>
            </a-col>
        </a-table>

        <div v-if="selectedMap != null">

            <h4 class="wt-header d-flex">
                <div class="flex-grow-1">
                    Viewing clan matches on {{ selectedMap }}
                </div>

                <span @click="selectedMap = null">
                    &times;
                </span>
            </h4>

            <clan-match-list :matches="selectedMapMatches"></clan-match-list>

        </div>
    </div>
</template>

<script lang="ts">
    import Vue, { PropType } from "vue";
    import { Loadable, Loading } from "Loading";

    import { ApiBarClan } from "model/clan/ApiBarClan";
    import { BarClanFavoriteMap } from "model/clan/BarClanFavoriteMap";

    import ClanMatchList from "./ClanMatchList.vue";
    import InfoHover from "components/InfoHover.vue";
    import ToggleButton from "components/ToggleButton";
    import ATable, { ABody, AFilter, AFooter, AHeader, ACol } from "components/ATable";

    import { BarClanMatchView, Common } from "../common";

    import "filters/MomentFilter";
    import "filters/TimeAgoFilter";
    import "filters/TimeAgoRelativeFilter";
    import "filters/LocaleFilter";
    import "filters/BarGamemodeFilter";

    export const ClanMaps = Vue.extend({
        props: {
            clan: { type: Object as PropType<ApiBarClan>, required: true }
        },

        data: function() {
            return {
                selectedMap: null as string | null
            }
        },

        methods: {

        },

        computed: {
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
                return Common.expandedMatches(this.clan);
            },

            selectedMapMatches: function(): Loading<BarClanMatchView[]> {
                if (this.selectedMap == null) {
                    return Loadable.idle();
                }

                return Loadable.loaded(this.expandedMatches.filter(iter => {
                    return iter.map == this.selectedMap;
                }));
            }
        },

        components: {
            ToggleButton, InfoHover,
            ClanMatchList,
            ATable, AHeader, ABody, AFooter, AFilter, ACol,
        }
    });
    export default ClanMaps;
</script>
