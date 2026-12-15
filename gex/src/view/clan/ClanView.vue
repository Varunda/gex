<template>
    <div>
        <div class="alert alert-warning text-center">
            <span class="ph-fill ph-barricade"></span>
            <b>Work in progress</b>
            <span class="ph-fill ph-barricade"></span>
        </div>

        <div>
            <a href="/clans">
                <small>
                    <span class="ph ph-caret-left"></span>
                    View all clans
                </small>
            </a>
        </div>

        <div v-if="clan.state == 'idle'"></div>

        <div v-else-if="clan.state == 'loading'">
            Loading...
        </div>

        <div v-else-if="clan.state == 'loaded'">

            <h1 class="text-center border-bottom pb-2 mb-4">
                {{ clan.data.clan.tag }}
            </h1>

            <div v-if="clan.data.clan.visible == false && clan.data.clan.forceVisible == false" class="alert alert-info text-center">
                <b>Clan is not visible</b>
                <br>
                This clan is not visible or forced visible.
                Certainity: {{ clan.data.clan.certainity | locale(2) }}
            </div>

            <ul class="nav nav-tabs border-bottom-0 justify-content-center">
                <li class="nav-item" @click="selectTab('overview')">
                    <a class="nav-link border" :class=" [ selectedTab == 'overview' ? 'bg-light text-dark fw-bold border-bottom-0' : 'text-light' ]">
                        Overview
                    </a>
                </li>
                <li class="nav-item" @click="selectTab('members')">
                    <a class="nav-link border" :class=" [ selectedTab == 'members' ? 'bg-light text-dark fw-bold border-bottom-0' : 'text-light' ]">
                        Members
                    </a>
                </li>
                <li class="nav-item" @click="selectTab('maps')">
                    <a class="nav-link border" :class=" [ selectedTab == 'maps' ? 'bg-light text-dark fw-bold border-bottom-0' : 'text-light' ]">
                        Maps
                    </a>
                </li>
                <li class="nav-item" @click="selectTab('matches')">
                    <a class="nav-link border" :class=" [ selectedTab == 'matches' ? 'bg-light text-dark fw-bold border-bottom-0' : 'text-light' ]">
                        Matches
                    </a>
                </li>
                <li class="nav-item" @click="selectTab('groups')">
                    <a class="nav-link border" :class=" [ selectedTab == 'groups' ? 'bg-light text-dark fw-bold border-bottom-0' : 'text-light' ]">
                        Groups
                    </a>
                </li>
                <li class="nav-item" @click="selectTab('matchups')">
                    <a class="nav-link border" :class=" [ selectedTab == 'matchups' ? 'bg-light text-dark fw-bold border-bottom-0' : 'text-light' ]">
                        Clan matchups
                    </a>
                </li>
            </ul>

            <keep-alive>
                <component :is="selectedComponent" :clan="clan.data" @change-tab="selectTab"></component>
            </keep-alive>

            <div v-if="canToggleForceVisible" class="mb-5">
                <h5 class="wt-header bg-secondary text-light">
                    Admin tools
                </h5>

                <button v-if="canToggleForceVisible" class="btn btn-secondary" @click="toggleForceVisible">
                    Toggle force visible ({{ clan.data.clan.forceVisible }})
                </button>

                <button class="btn btn-info" @click="queueUpdate">
                    Queue update
                </button>
            </div>
        </div>
    </div>
</template>

<style>
    .join-plus > *:not(:last-child)::after {
        content: "+";
        padding: 0.25rem;
    }

    .member-list {
        max-width: 300px;
        word-break: break-word;
        white-space: normal;
        background-color: var(--bs-secondary-bg);
        padding: 0rem 0.5rem;
        border-radius: 0.5rem;
        display: inline-block;
    }

</style>

<script lang="ts">
    import Vue from "vue";
    import { Loadable, Loading } from "Loading";
    import Toaster from "Toaster";

    import { ApiBarClan } from "model/clan/ApiBarClan";

    import { BarClanApi } from "api/BarClanApi";

    import InfoHover from "components/InfoHover.vue";
    import ToggleButton from "components/ToggleButton";
    import ATable, { ABody, AFilter, AFooter, AHeader, ACol } from "components/ATable";

    import ClanOverview from "./components/ClanOverview.vue";
    import ClanMembers from "./components/ClanMembers.vue";
    import ClanMatches from "./components/ClanMatches.vue";
    import ClanMaps from "./components/ClanMaps.vue";
    import ClanGroups from "./components/ClanGroups.vue";
    import ClanMatchups from "./components/ClanMatchups.vue";

    import AccountUtil from "util/Account";
    import TimeUtils from "util/Time";

    import "filters/MomentFilter";
    import "filters/TimeAgoFilter";
    import "filters/TimeAgoRelativeFilter";
    import "filters/LocaleFilter";
    import "filters/BarGamemodeFilter";

    export const ClanView = Vue.extend({
        props: {

        },

        data: function() {
            return {
                clanID: "" as string,
                clan: Loadable.idle() as Loading<ApiBarClan>,

                selectedTab: "overview" as string,
                selectedComponent: "ClanOverview" as string,

                times: [] as string[],
                days: [] as string[],

                options: {
                    showLowCertainity: false as boolean,
                    showActivityTable: false as boolean
                },
            }
        },

        mounted: function(): void {
            document.title = "Gex / Clan / loading...";

            const parts: string[] = location.pathname.split("/");
            if (parts.length < 3) {
                throw `ClanView> invalid URL passed '${location.pathname}': expected at least 3 parts after split on '/'`;
            }

            if (parts[1] != "clan") {
                throw `ClanView> expected 'clan' in parts[1], got '${parts[1]}' instead`;
            }
            this.clanID = parts[2];
            console.log(`ClanView> parsed clanID [clanID=${this.clanID}]`);
            this.loadClan();

            if (parts.length >= 4 && parts[3] != "") {
                console.log(`ClanView> viewing tab '${parts[3]}'`);
                this.selectTab(parts[3]);
            }
        },

        methods: {
            loadClan: async function(): Promise<void> {
                this.clan = Loadable.loading();
                this.clan = await BarClanApi.getClan(this.clanID);
            },

            selectTab: function(tab: string): void {
                console.log(`ClanView> selecting tab '${tab}'`);
                this.selectedTab = tab.toLowerCase();

                if (this.selectedTab == "overview") {
                    this.selectedComponent = "ClanOverview";
                } else if (this.selectedTab == "members") {
                    this.selectedComponent = "ClanMembers";
                } else if (this.selectedTab == "matches") {
                    this.selectedComponent = "ClanMatches";
                } else if (this.selectedTab == "maps") {
                    this.selectedComponent = "ClanMaps";
                } else if (this.selectedTab == "groups") {
                    this.selectedComponent = "ClanGroups";
                } else if (this.selectedTab == "matchups") {
                    this.selectedComponent = "ClanMatchups";
                } else {
                    throw `ClanView> unhandled tab select '${this.selectedTab}'`;
                }

                const url = new URL(location.href);
                history.pushState({ path: url.href }, "", `/clan/${this.clanID}/${this.selectedTab}`);
            },

            toggleForceVisible: async function(): Promise<void> {
                const ret: Loading<void> = await BarClanApi.toggleForceVisible(this.clanID);
                if (ret.state == "loaded") {
                    Toaster.add(`Toggled visibility`, `Successfully toggled visibility for ${this.clanID}`, "success");
                    this.loadClan();
                }
            },

            queueUpdate: async function(): Promise<void> {
                const ret: Loading<void> = await BarClanApi.queueUpdate(this.clanID);
                if (ret.state == "loaded") {
                    Toaster.add(`Update queue`, `Queued clan update for ${this.clanID}`, "success");
                }
            },
        },

        computed: {
            canToggleForceVisible: function(): boolean {
                return AccountUtil.hasPermission("Gex.Clan.ForceVisible");
            },

            gexFirstGame: function(): string {
                if (this.clan.state != "loaded") {
                    return "";
                }

                return TimeUtils.format(this.clan.data.firstGexMatch, "yyyy-MM-dd");
            }
        },

        components: {
            ClanOverview, ClanMembers, ClanMatches, ClanMaps, ClanGroups, ClanMatchups,
            ToggleButton, InfoHover,
            ATable, AHeader, ABody, AFooter, AFilter, ACol,
        }
    });
    export default ClanView;

</script>