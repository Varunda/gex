<template>
    <div>

        <div class="alert alert-warning text-center">
            <b>Work in progress</b>
        </div>

        <div v-if="clan.state == 'idle'"></div>

        <div v-else-if="clan.state == 'loading'">
            Loading...
        </div>

        <div v-else-if="clan.state == 'loaded'">
            <div class="alert alert-info text-center">
                Gex only has matches from after {{ clan.data.firstGexMatch | moment("yyyy-MM-dd") }}
            </div>

            <h3>
                {{ clan.data.clan.tag }}
            </h3>

            <h6>
                First seen: {{ clan.data.clan.founded | moment }}
            </h6>

            <h6>
                Players: {{ clan.data.clan.playerCount }}
            </h6>

            <div>
                Last updated: {{ clan.data.clan.lastUpdated | timeAgo }} ago / {{ clan.data.clan.lastUpdated | moment }} 
            </div>

            <div>
                <h5>Members</h5>

                <a-table :entries="members">

                    <a-col>
                        <a-header>
                            <b>Member</b>
                        </a-header>

                        <a-body v-slot="entry">
                            <a :href="'/user/' + entry.userID">
                                {{ entry.username }}
                            </a>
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

                    <a-col>
                        <a-header>
                            <b>Games w/ clan</b>
                        </a-header>

                        <a-body v-slot="entry">
                            {{ entry.gamesWithClan | locale(0) }}
                        </a-body>
                    </a-col>

                    <a-col>
                        <a-header>
                            <b>Certainity</b>
                        </a-header>

                        <a-body v-slot="entry">
                            {{ entry.certainity | locale(2) }}
                        </a-body>
                    </a-col>
                </a-table>
            </div>

            <div>
                Favorite maps

                <a-table :entries="favoriteMaps"
                    default-sort-field="playCount" default-sort-order="desc">

                    <a-col sort-field="mapName">
                        <a-header>
                            <b>Map</b>
                        </a-header>

                        <a-body v-slot="entry">
                            {{ entry.mapName }}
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
                </a-table>

            </div>

        </div>
    </div>
    
</template>

<script lang="ts">
    import Vue from "vue";
    import { Loadable, Loading } from "Loading";

    import { ApiBarClan } from "model/clan/ApiBarClan";
    import { BarClanFavoriteMap } from "model/clan/BarClanFavoriteMap";
    import { BasicBarUser } from "model/BarUser";

    import { BarClanApi } from "api/BarClanApi";

    import "filters/MomentFilter";
    import "filters/TimeAgoFilter";

    import ATable, { ABody, AFilter, AFooter, AHeader, ACol } from "components/ATable";
    import InfoHover from "components/InfoHover.vue";

    type BarClanMemberView = {
        userID: number,
        username: string,
        joined: Date,
        gamesWithClan: number,
        gamesPlayed: number,
        favoriteGamemode: number,
        certainity: number,
    };

    export const ClanView = Vue.extend({
        props: {

        },

        data: function() {
            return {
                clanID: "" as string,
                clan: Loadable.idle() as Loading<ApiBarClan>
            }
        },

        mounted: function(): void {
            document.title = "Gex / Clan / loading...";
            this.clanID = location.pathname.split("/")[2];
            console.log(`MatchPoolView> parsed poolID [clanID=${this.clanID}]`);
            this.loadClan();
        },

        methods: {
            loadClan: async function(): Promise<void> {
                this.clan = Loadable.loading();
                this.clan = await BarClanApi.getClan(this.clanID);

                if (this.clan.state == "loaded") {
                    document.title = `Gex / Clan / ${this.clan.data.clan.tag}`;
                }
            }
        },

        computed: {

            favoriteMaps: function(): Loading<BarClanFavoriteMap[]> {
                if (this.clan.state != "loaded") {
                    return Loadable.rewrap(this.clan);
                }
                return Loadable.loaded(this.clan.data.favoriteMaps);
            },

            members: function(): Loading<BarClanMemberView[]> {
                if (this.clan.state != "loaded") {
                    return Loadable.rewrap(this.clan);
                }

                const users: BasicBarUser[] = this.clan.data.memberUsers;
                return Loadable.loaded(this.clan.data.members.map(iter => {
                    const user: BasicBarUser | undefined = users.find(i => i.userID == iter.userID);

                    return {
                        userID: iter.userID,
                        username: user?.username ?? "<missing userID>",
                        joined: iter.joined,
                        gamesWithClan: iter.gamesWithClan,
                        gamesPlayed: iter.gamesPlayed,
                        favoriteGamemode: iter.favoriteGamemode,
                        certainity: iter.certainity
                    }
                }));
            }

        },

        components: {
            ATable, AHeader, ABody, AFooter, AFilter, ACol,
        }
    });
    export default ClanView;

</script>