<template>
    <div>
        <div class="wt-header border-0" style="white-space: nowrap; text-wrap: wrap;">
            <h2 class="d-inline-block mb-0">
                Recorded matches
            </h2>

            <wbr/>

            <h6 class="d-inline-block mb-0">
                Only includes public PvP matches
            </h6>
        </div>

        <toggle-button v-model="showOutcome" class="mb-2">
            Show outcome
        </toggle-button>

        <a-table :entries="loadableMatches"
            :show-filters="true"
            :default-page-size="25" :overflow-wrap="true"
            default-sort-field="startTime" default-sort-order="desc">

            <a-col sort-field="startTime">
                <a-header>
                    <b>Timestamp</b>
                </a-header>

                <a-body v-slot="entry">
                    <a :href="'/match/' + entry.id">
                        {{ entry.startTime | moment }}
                    </a>
                </a-body>
            </a-col>

            <a-col>
                <a-header>
                    <b title="Faction this user played as during this match">Faction</b>
                </a-header>

                <a-body v-slot="entry">
                    <faction-icon :faction="playerFaction(entry)" :width="24"></faction-icon>
                </a-body>
            </a-col>

            <a-col>
                <a-header>
                    <b>Map</b>
                </a-header>

                <a-filter field="map" type="string" method="input" max-width="24ch"
                    :conditions="[ 'contains', 'equals' ]">
                </a-filter>

                <a-body v-slot="entry">
                    {{ entry.map }}
                </a-body>
            </a-col>

            <a-col>
                <a-header>
                    <b>Position</b>
                </a-header>

                <a-filter field="playerPosition" type="string" method="input" max-width="20ch"
                    :conditions="[ 'contains', 'equals', 'empty', 'not_empty' ]">
                </a-filter>

                <a-body v-slot="entry">
                    {{ entry.playerPosition }}
                </a-body>
            </a-col>

            <a-col>
                <a-header>
                    <b>Teams</b>
                </a-header>

                <a-body v-slot="entry">
                    <span v-if="isFFA(entry)">
                        {{ entry.allyTeams.length }} way FFA
                    </span>
                    <span v-else>
                        {{ entry.allyTeams.map(iter => iter.playerCount).join(" v ") }}
                    </span>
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

            <a-col sort-field="durationMs">
                <a-header>
                    <b>Duration</b>
                </a-header>

                <a-body v-slot="entry">
                    {{ entry.durationMs / 1000 | mduration }}
                </a-body>
            </a-col>

            <a-col>
                <a-header>
                    <b>Outcome</b>
                </a-header>

                <a-body v-slot="entry">
                    <span v-if="showOutcome" :class="'outcome-' + outcome(entry)">
                        {{ outcome(entry) }}
                    </span>
                    <span v-else @click="showOutcome = true" title="Outcome hidden, click here to show, or click the 'Show outcome' button">
                        ??
                    </span>
                </a-body>
            </a-col>

            <a-col>
                <a-header>
                    <b>Avg. Rating</b>
                    <info-hover text="Average rating of all the players in the lobby, and the difference between this user's rating and the average"></info-hover>
                </a-header>

                <a-body v-slot="entry">
                    <span v-if="entry.wrongSkillValues == true" class="ph-fill ph-warning-octagon text-warning"
                        title="This match contains the wrong skill values for this gamemode">
                    </span>
                    <user-match-rating-cell :user-id="user.userID" :match="entry"></user-match-rating-cell>
                </a-body>
            </a-col>

            <a-col>
                <a-header>
                    <b>Link</b>
                </a-header>

                <a-body v-slot="entry">

                    <v-popover trigger="hover" placement="left">
                        <a :href="'/match/' + entry.id">
                            View<span style="text-decoration: none; padding-left: 0.25rem;">
                                <span v-if="entry.isBadGameVersion == true" class="ph-fill ph-warning-octagon text-danger"
                                    title="This match is for a bad version and cannot be processed"></span>

                                <span v-else-if="entry.processing == null || entry.processing.actionsParsed == null" class=" ph-fill ph-traffic-cone text-warning"
                                    title="This match has not been fully processed!">
                                </span>
                            </span>
                        </a>

                        <template slot="popover">
                            <match-info :match="entry" :show-time="false"></match-info>
                        </template>
                    </v-popover>
                </a-body>
            </a-col>
        </a-table>
    </div>
    
</template>

<style scoped>
    .outcome-Won {
        color: var(--bs-success-text-emphasis);
    }

    .outcome-Tie {
        color: var(--bs-blue);
    }

    .outcome-Lost {
        color: var(--bs-danger-text-emphasis);
    }
</style>

<script lang="ts">
    import Vue, { PropType } from "vue";
    import { Loadable, Loading } from "Loading";

    import VTooltip from 'v-tooltip';
    Vue.use(VTooltip);

    import ATable, { ABody, AFilter, AFooter, AHeader, ACol } from "components/ATable";
    import InfoHover from "components/InfoHover.vue";
    import ToggleButton from "components/ToggleButton";
    import MatchInfo from "components/app/MatchInfo.vue";
    import FactionIcon from "components/app/FactionIcon";

    import { BarUser } from "model/BarUser";
    import { BarMatch } from "model/BarMatch";
    import { BarMatchAllyTeam } from "model/BarMatchAllyTeam";
    import { BarMatchPlayer } from "model/BarMatchPlayer";
    import { BarMatchTeam } from "model/BarMatchTeam";

    import "filters/BarGamemodeFilter";

    import LocaleUtil from "util/Locale";
    import { GamemodeUtil } from "util/Gamemode";
    import { FactionUtil } from "util/Faction";

    const UserMatchRatingCell = Vue.extend({
        props: {
            UserId: { type: Number, required: true },
            match: { type: Object as PropType<BarMatch>, required: true }
        },

        computed: {
            avgSkill: function(): number {
                const totalSkill: number = this.match.players.reduce((acc, iter) => acc += iter.skill, 0);
                const avgSkill: number = totalSkill / this.match.players.length;

                return avgSkill;
            },

            userSkill: function(): number {
                const player: BarMatchPlayer | undefined = this.match.players.find(iter => iter.userID == this.UserId);
                return player?.skill ?? 0;
            },

            skillDiff: function(): number {
                return Math.abs(this.avgSkill - this.userSkill);
            },

            titleText: function(): string {
                return `User's skill was ${LocaleUtil.locale(this.skillDiff, 2)} ${this.avgSkill > this.userSkill ? "below" : "above"} the average skill in the lobby`;
            },

            cssStyle: function(): object {
                return {
                    "color": ((this.userSkill > this.avgSkill) ? "var(--bs-warning-text-emphasis)" : "var(--bs-info-text-emphasis)") + " !important",
                    //"text-decoration": "underline"
                };
            }
        },

        template: `
            <span class="font-monospace">
                {{ avgSkill | locale(2) }}

                <small class="text-muted" :title="titleText" :style="cssStyle">
                    <span v-if="avgSkill > userSkill"><wbr>-</span><span v-else>+</span>{{ Math.abs(avgSkill - userSkill) | locale(2) }}
                </small>
            </span>
        `
    });

    type MatchAndPosition = BarMatch & {
        playerPosition: string | null;
    };

    export const UserMatches = Vue.extend({
        props: {
            matches: { type: Array as PropType<BarMatch[]>, required: true },
            user: { type: Object as PropType<BarUser>, required: true }
        },

        data: function() {
            return {
                showOutcome: false as boolean
            }
        },

        created: function(): void {

        },

        methods: {
            isFFA: function(match: BarMatch): boolean {
                return match.allyTeams.length > 2 && Math.max(...match.allyTeams.map(iter => iter.playerCount)) == 1;
            },

            playerFaction: function(match: BarMatch): number {
                const player: BarMatchPlayer | undefined = match.players.find(iter => iter.userID == this.user.userID);
                if (player == undefined) {
                    console.warn(`UserMatches> how is player not in this match? [gameID=${match.id}] [userID=${this.user.userID}]`);
                    return 1;
                }

                const team: BarMatchTeam | undefined = match.teams.find(iter => iter.teamID == player.teamID);

                return FactionUtil.getValue((team?.faction) ?? "Armada");
            },

            outcome: function(match: BarMatch): string {
                const winner: BarMatchAllyTeam[] = match.allyTeams.filter(iter => iter.won == true);
                if (winner.length == 0) {
                    return "Tie";
                }

                const player = match.players.find(iter => iter.userID == this.user.userID);
                if (player == undefined) {
                    console.error(`UserMatches> user was not a player? ${this.user.userID}`);
                    return "Unknown";
                }

                if (winner.find(iter => iter.allyTeamID == player.allyTeamID) != undefined) {
                    return "Won";
                }

                return "Lost";
            },

            playerPosition: function(match: BarMatch): string | null {
                const player: BarMatchPlayer | undefined = match.players.find(iter => iter.userID == this.user.userID);
                if (player == undefined) {
                    console.warn(`UserMatches> how is player not in this match? [gameID=${match.id}] [userID=${this.user.userID}]`);
                    return null;
                }

                const team: BarMatchTeam | undefined = match.teams.find(iter => iter.teamID == player.teamID);
                if (team == undefined) {
                    console.warn(`UserMatches> missing team for player [gameID=${match.id}] [playerID=${player.playerID}] [teamID=${player.teamID}]`);
                    return null;
                }

                return team.startSpotLabel;
            }
        },

        computed: {
            loadableMatches: function(): Loading<MatchAndPosition[]> {
                return Loadable.loaded(this.matches.map(iter => {
                    return {
                        ...iter,
                        playerPosition: this.playerPosition(iter)
                    };
                }));
            },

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
            UserMatchRatingCell,
            ATable, AHeader, ABody, AFooter, AFilter, ACol,
            InfoHover, ToggleButton, MatchInfo, FactionIcon
        }
    });
    export default UserMatches;
</script>