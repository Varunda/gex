
<template>
    <a-table :entries="matches"
        default-sort-field="startTime" default-sort-order="desc"
        :default-page-size="10"
        :show-filters="true" :hover="true" :overflow-wrap="true">

        <a-col sort-field="startTime">
            <a-header>
                <b>Start time</b>
            </a-header>

            <a-body v-slot="entry">
                <a :href="'/match/' + entry.gameID" target="_blank" ref="nofollow">
                    {{ entry.startTime | moment }}
                </a>
            </a-body>
        </a-col>                

        <a-col>
            <a-header>
                <b>Map</b>
            </a-header>

            <a-filter field="map" type="string" method="input"
                :conditions="[ 'contains', 'equals' ]">
            </a-filter>

            <a-body v-slot="entry">
                {{ entry.map }}
            </a-body>
        </a-col>

        <a-col>
            <a-header>
                <b>Gamemode</b>
            </a-header>

            <a-filter field="gamemode" type="number" method="dropdown" :source="source.gamemode"
                :conditions="[ 'equals' ]">
            </a-filter>

            <a-body v-slot="entry">
                {{ entry.gamemode | gamemode }}
            </a-body>
        </a-col>

        <a-col>
            <a-header>
                <b>Won</b>
            </a-header>

            <a-body v-slot="entry">
                <span v-if="entry.gamemode != 1">
                    <span v-if="entry.won == true" class="text-win">
                        Won
                    </span>
                    <span v-else class="text-loss">
                        Loss
                    </span>
                </span>
                <span v-else class="text-muted" title="This game is a duel between two clan members">
                    --
                </span>
            </a-body>
        </a-col>

        <a-col>
            <a-header>
                <b>Members</b>
            </a-header>

            <a-filter field="memberString" type="string" method="input" :split-space="true" max-width="300px"
                :conditions="[ 'contains', 'equals' ]">
            </a-filter>

            <a-body v-slot="entry">
                <div style="max-width: 300px" class="member-list join-plus">
                    <span v-for="user in entry.memberUsers" :key="user.userID">
                        <a :href="'/user/' + user.userID" target="_blank" ref="nofollow">{{ user.username }}</a><wbr>
                    </span>
                </div>
            </a-body>
        </a-col>

        <a-col>
            <a-header>
                <b>Opponent clans</b>
            </a-header>

            <a-filter field="opponentClanString" type="string" method="input"
                :conditions="[ 'contains', 'equals' ]" max-width="12ch">
            </a-filter>

            <a-body v-slot="entry">
                <span v-for="clan in entry.opposingClans" :key="clan.id" class="info-pill">
                    <a :href="'/clan/' + clan.id">
                        {{ clan.tag }}
                    </a>
                </span>
            </a-body>
        </a-col>
    </a-table>
    
</template>

<script lang="ts">
    import Vue, { PropType } from "vue";
    import { Loading } from "Loading";

    import { BarClanMatchView } from "../common";

    import ATable, { ABody, AFilter, AFooter, AHeader, ACol } from "components/ATable";

    import { GamemodeUtil } from "util/Gamemode";

    import "filters/MomentFilter";
    import "filters/TimeAgoFilter";
    import "filters/TimeAgoRelativeFilter";
    import "filters/LocaleFilter";
    import "filters/BarGamemodeFilter";

    export const ClanMatchList = Vue.extend({
        props: {
            matches: { type: Object as PropType<Loading<BarClanMatchView[]>>, required: true }
        },

        computed: {
            source: function() {
                return {
                    gamemode: [
                        { key: "All", value: null },
                        { key: "Duel", value: GamemodeUtil.DUEL },
                        { key: "Small team", value: GamemodeUtil.SMALL_TEAM },
                        { key: "Large team", value: GamemodeUtil.LARGE_TEAM },
                        { key: "FFA", value: GamemodeUtil.FFA },
                        { key: "Team FFA", value: GamemodeUtil.TEAM_FFA }
                    ]
                }
            }
        },

        components: {
            ATable, AHeader, ABody, AFooter, AFilter, ACol
        }
    });
    export default ClanMatchList;

</script>