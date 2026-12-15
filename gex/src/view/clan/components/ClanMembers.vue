<template>
    <div>
        <h2 class="wt-header-no-border mb-0">
            Members
        </h2>

        <a-table :entries="members" class="mb-1"
            default-sort-field="rating" default-sort-order="desc"
            :default-page-size="25">

            <a-col sort-field="username">
                <a-header>
                    <b>Member</b>
                </a-header>

                <a-body v-slot="entry">
                    <a :href="'/user/' + entry.userID">
                        {{ entry.username }}
                    </a>

                    <span v-if="entry.visible == false" class="ph ph-warning-circle text-warning" title="This member is unlikely to actually be in this clan"></span>
                </a-body>
            </a-col>

            <a-col>
                <a-header>
                    <b>Joined</b>
                </a-header>

                <a-body v-slot="entry">
                    {{ entry.joined | moment }}
                </a-body>
            </a-col>

            <a-col sort-field="rating">
                <a-header>
                    <b>Rating</b>
                    <info-hover text="Skill of the member's highest gamemode rating"></info-hover>
                </a-header>

                <a-body v-slot="entry">
                    {{ entry.rating | locale(2) }}
                    <small>
                        (on {{ entry.ratingGamemode | gamemode }})
                    </small>
                </a-body>
            </a-col>

            <a-col sort-field="lastClanMatch">
                <a-header>
                    <b>Last clan game</b>
                    <info-hover text="When this member last played a game with another clan member"></info-hover>
                </a-header>

                <a-body v-slot="entry">
                    <span :title="entry.lastClanMatch | moment">
                        <span v-if="entry.inactive == true" class="ph-fill ph-bed" title="Inactive"></span>
                        {{ entry.lastClanMatch | timeAgoRelative }}
                    </span>
                </a-body>
            </a-col>

            <a-col>
                <a-header>
                    <b>Clan games</b>
                    <info-hover text="How many times this member has played with another clan member in a match"></info-hover>
                </a-header>

                <a-body v-slot="entry">
                    {{ entry.gamesWithClan | locale(0) }}
                </a-body>
            </a-col>

            <a-col>
                <a-header>
                    <b>View matches</b>
                    <info-hover text="View clan matches this member has played in"></info-hover>
                </a-header>

                <a-body v-slot="entry">
                    <a href="javascript:void(0);" @click="selectedMember = entry">
                        View
                    </a>
                </a-body>
            </a-col>
        </a-table>

        <div class="mb-4">
            <div v-if="options.showLowCertainity == false && members.state == 'loaded'" class="text-muted">
                Hiding {{ clan.members.length - members.data.length }} members due to low certainity of clan membership.
                <a href="javascript:void(0);" @click="options.showLowCertainity = true">Show low certainity members.</a>
            </div>
            <div v-if="options.showLowCertainity == true" class="text-muted">
                Showing all possible clan members, including low certainity members.
                <a href="javascript:void(0);" @click="options.showLowCertainity = false">Hide low certainity members.</a>
            </div>
        </div>

        <div v-if="selectedMember != null">
            <h4 class="wt-header d-flex">
                <div class="flex-grow-1">
                    Viewing clan matches for 
                    <b>{{ selectedMember.username }}</b>
                </div>

                <span @click="selectedMember = null">
                    &times;
                </span>
            </h4>

            <clan-match-list :matches="selectedMatches"></clan-match-list>

            <span class="text-muted">
                The number of matches in this table may be less than {{ selectedMember.gamesWithClan }} due to duels not being included
            </span>
        </div>
    </div>
    
</template>

<script lang="ts">
    import Vue, { PropType } from "vue";
    import { Loadable, Loading } from "Loading";
    import Toaster from "Toaster";

    import { ApiBarClan } from "model/clan/ApiBarClan";
    import { BasicBarUser } from "model/BarUser";

    import ClanMatchList from "./ClanMatchList.vue";
    import InfoHover from "components/InfoHover.vue";
    import ToggleButton from "components/ToggleButton";
    import ATable, { ABody, AFilter, AFooter, AHeader, ACol } from "components/ATable";

    import "filters/MomentFilter";
    import "filters/TimeAgoFilter";
    import "filters/TimeAgoRelativeFilter";
    import "filters/LocaleFilter";
    import "filters/BarGamemodeFilter";

    import { BarClanMatchView, Common } from "../common";

    type BarClanMemberView = {
        userID: number,
        username: string,
        joined: Date,
        gamesWithClan: number,
        gamesPlayed: number,
        favoriteGamemode: number,
        certainity: number,
        visible: boolean,
        rating: number,
        ratingGamemode: number,
        lastClanMatch: Date,
        inactive: boolean,
    };

    export const ClanMembers = Vue.extend({
        props: {
            clan: { type: Object as PropType<ApiBarClan>, required: true }
        },

        data: function() {
            return {
                selectedMember: null as BarClanMemberView | null,

                options: {
                    showLowCertainity: false as boolean,
                },
            }
        },

        methods: {

        },

        computed: {
            members: function(): Loading<BarClanMemberView[]> {

                const users: BasicBarUser[] = this.clan.memberUsers;
                return Loadable.loaded(this.clan.members
                    .filter(iter => {
                        return this.options.showLowCertainity || iter.certainity >= 2 || iter.gamesWithClan >= 15;
                    }).map(iter => {
                        const user: BasicBarUser | undefined = users.find(i => i.userID == iter.userID);

                        const inactive: boolean = (new Date()).getTime() - iter.lastClanMatch.getTime() >= (1000 * 60 * 60 * 24 * 30);

                        return {
                            userID: iter.userID,
                            username: user?.username ?? "<missing userID>",
                            joined: iter.joined,
                            gamesWithClan: iter.gamesWithClan,
                            gamesPlayed: iter.gamesPlayed,
                            favoriteGamemode: iter.favoriteGamemode,
                            certainity: iter.certainity,
                            visible: iter.visible,
                            rating: iter.rating,
                            ratingGamemode: iter.ratingGamemode,
                            lastClanMatch: iter.lastClanMatch,
                            inactive: inactive
                        };
                }));
            },

            expandedMatches: function(): BarClanMatchView[] {
                return Common.expandedMatches(this.clan);
            },

            selectedMatches: function(): Loading<BarClanMatchView[]> {
                if (this.selectedMember == null) {
                    return Loadable.idle();
                }

                return Loadable.loaded(this.expandedMatches.filter(iter => {
                    return iter.memberIDs.indexOf(this.selectedMember!.userID) > -1;
                }));
            }
        },

        components: {
            ToggleButton, InfoHover,
            ClanMatchList,
            ATable, AHeader, ABody, AFooter, AFilter, ACol,
        }
    });
    export default ClanMembers;

</script>