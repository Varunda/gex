import { MapUtil } from "util/MapUtil";
import Vue from "vue";

Vue.filter("mapName", (mapName: string): string => {
    return MapUtil.getNameNameWithoutVersion(mapName);
});