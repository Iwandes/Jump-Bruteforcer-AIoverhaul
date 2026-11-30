using System.Collections.Generic;

namespace Jump_Bruteforcer
{
    public static class Localization
    {
        public static string CurrentLanguage { get; private set; } = "en";

        private static readonly Dictionary<string, Dictionary<string, string>> Translations = new()
        {
            ["en"] = new()
            {
                // Main window
                ["ImportMap"] = "Import Map",
                ["StartSearch"] = "Start Search",
                ["ToggleHeatmap"] = "Toggle Heatmap",
                ["AutoUpdateHeatmap"] = "Auto-update heatmap",
                ["CopyMacro"] = "Copy Macro",
                ["NodesVisited"] = "Nodes Visited",
                ["TimeTaken"] = "Time Taken",
                ["StartX"] = "Start X",
                ["StartY"] = "Start Y",
                ["GoalX"] = "Goal X",
                ["GoalY"] = "Goal Y",
                ["StartVSpeed"] = "Start VSpeed",
                ["TabStart"] = "Start Parameters",
                ["TabResults"] = "Search Results",
                ["EditHitboxes"] = "Edit Hitboxes",
                ["WaterOffset"] = "Water check with gravity offset (1px)",
                ["GoalOverSpike"] = "Spike + goal counts as goal",
                ["SnapSpike"] = "Kill if platform snap hits spike",
                ["WrapH"] = "Wrap left-right",
                ["WrapV"] = "Wrap up-down",
                ["InitialGravity"] = "Initial Gravity",
                ["WalkSpeed"] = "Walk Speed",
                ["FirstJump"] = "First Jump",
                ["SecondJump"] = "Second Jump",
                ["Gravity"] = "Gravity",
                ["MaxFall"] = "Max Fall",
                ["MaxJumps"] = "Max Jumps",
                ["ResetPhysics"] = "Reset Defaults",
                ["GravityNormal"] = "Normal",
                ["GravityInverted"] = "Inverted",
                ["CancelSearch"] = "Cancel Search",
                ["ImportFailed"] = "Failed to import map with error:\n{0}",
                ["SearchFailure"] = "No solution found",
                ["SearchCancelled"] = "SEARCH CANCELLED",
                ["Frames"] = "Frames",
                ["VerticalInputs"] = "Vertical inputs",
                ["HorizontalInputs"] = "Horizontal inputs",
                ["InputsPerFrame"] = "Inputs per frame",

                // Hitbox editor
                ["HitboxEditorTitle"] = "Edit Hitboxes",
                ["HitboxImagesTab"] = "Hitbox Images",
                ["OriginsTab"] = "Origins and Offsets",
                ["Change"] = "Change",
                ["RestoreDefault"] = "Restore Default",
                ["RestoreAll"] = "Restore All Defaults",
                ["ConfirmRestoreOne"] = "Restore default hitbox for '{0}'?",
                ["Close"] = "Close",
                ["PlayerOrigin"] = "Player Origin (dilation)",
                ["PlatformBBox"] = "Platform Bounding Box",
                ["OffX"] = "OffX:",
                ["OffY"] = "OffY:",
                ["WidthShort"] = "W:",
                ["HeightShort"] = "H:",
                ["LandNormal"] = "Land Normal:",
                ["LandUpside"] = "Land Upside:",
                ["UpsideCheck"] = "Upside Check:",
                ["AppleOffset"] = "Apple Offset",
                ["StartOffset"] = "Player Start Offset",
                ["WarpOffset"] = "Warp Offset",
                ["SaveParams"] = "Save Parameters",
                ["SelectHitboxFirst"] = "Please select a hitbox first.",
                ["SelectNewImageTitle"] = "Select new hitbox image for {0}",
                ["HitboxUpdated"] = "Hitbox '{0}' updated. Current map collision has been refreshed.",
                ["ReplaceFailed"] = "Failed to replace hitbox:\n{0}",
                ["NoDefaults"] = "No default hitboxes found.",
                ["ConfirmRestore"] = "Restore all hitboxes to their original defaults?",
                ["ConfirmTitle"] = "Confirm",
                ["Restored"] = "All hitboxes restored to defaults. Current map collision has been refreshed.",
                ["RestoreFailed"] = "Failed to restore defaults:\n{0}",
                ["ParamsSaved"] = "Parameters saved. Current map has been refreshed.",
                ["InvalidNumber"] = "Invalid number or save failed:\n{0}",
                ["ErrorTitle"] = "Error",
                ["InfoTitle"] = "Information",
                ["WarningTitle"] = "Warning",
            },
            ["zh"] = new()
            {
                // Main window
                ["ImportMap"] = "导入地图",
                ["StartSearch"] = "开始搜索",
                ["ToggleHeatmap"] = "切换热力图",
                ["AutoUpdateHeatmap"] = "自动更新热力图",
                ["CopyMacro"] = "复制宏",
                ["NodesVisited"] = "已访问节点",
                ["TimeTaken"] = "耗时",
                ["StartX"] = "起点 X",
                ["StartY"] = "起点 Y",
                ["GoalX"] = "终点 X",
                ["GoalY"] = "终点 Y",
                ["StartVSpeed"] = "初始垂直速度",
                ["TabStart"] = "起始参数",
                ["TabResults"] = "搜索结果",
                ["EditHitboxes"] = "编辑碰撞箱",
                ["WaterOffset"] = "水检测使用重力偏移（1像素）",
                ["GoalOverSpike"] = "同时碰到刺和终点时算终点",
                ["SnapSpike"] = "平台吸附到刺时立即判死",
                ["WrapH"] = "左右贯通",
                ["WrapV"] = "上下贯通",
                ["InitialGravity"] = "初始重力",
                ["WalkSpeed"] = "水平速度",
                ["FirstJump"] = "一段初速度",
                ["SecondJump"] = "二段初速度",
                ["Gravity"] = "重力",
                ["MaxFall"] = "最大下落速度",
                ["MaxJumps"] = "最大跳跃段数",
                ["ResetPhysics"] = "恢复默认",
                ["GravityNormal"] = "正重力",
                ["GravityInverted"] = "反重力",
                ["CancelSearch"] = "取消搜索",
                ["ImportFailed"] = "导入地图失败，错误信息：\n{0}",
                ["SearchFailure"] = "未找到解",
                ["SearchCancelled"] = "搜索已取消",
                ["Frames"] = "帧数",
                ["VerticalInputs"] = "垂直输入",
                ["HorizontalInputs"] = "水平输入",
                ["InputsPerFrame"] = "每帧输入",

                // Hitbox editor
                ["HitboxEditorTitle"] = "编辑碰撞箱",
                ["HitboxImagesTab"] = "碰撞箱图片",
                ["OriginsTab"] = "原点与偏移",
                ["Change"] = "更改",
                ["RestoreDefault"] = "恢复默认",
                ["RestoreAll"] = "恢复全部默认",
                ["ConfirmRestoreOne"] = "恢复「{0}」的默认碰撞箱？",
                ["Close"] = "关闭",
                ["PlayerOrigin"] = "玩家原点（膨胀）",
                ["PlatformBBox"] = "平台包围盒",
                ["OffX"] = "偏X:",
                ["OffY"] = "偏Y:",
                ["WidthShort"] = "宽:",
                ["HeightShort"] = "高:",
                ["LandNormal"] = "正重力着地:",
                ["LandUpside"] = "反重力着地:",
                ["UpsideCheck"] = "反重力检测:",
                ["AppleOffset"] = "苹果偏移",
                ["StartOffset"] = "玩家起点偏移",
                ["WarpOffset"] = "传送门偏移",
                ["SaveParams"] = "保存参数",
                ["SelectHitboxFirst"] = "请先选择一个碰撞箱。",
                ["SelectNewImageTitle"] = "为 {0} 选择新的碰撞箱图片",
                ["HitboxUpdated"] = "碰撞箱「{0}」已更新。当前地图的碰撞已刷新。",
                ["ReplaceFailed"] = "替换碰撞箱失败：\n{0}",
                ["NoDefaults"] = "未找到默认碰撞箱。",
                ["ConfirmRestore"] = "是否将所有碰撞箱恢复为原始默认值？",
                ["ConfirmTitle"] = "确认",
                ["Restored"] = "所有碰撞箱已恢复为默认值。当前地图的碰撞已刷新。",
                ["RestoreFailed"] = "恢复默认值失败：\n{0}",
                ["ParamsSaved"] = "参数已保存。当前地图已刷新。",
                ["InvalidNumber"] = "数字无效或保存失败：\n{0}",
                ["ErrorTitle"] = "错误",
                ["InfoTitle"] = "提示",
                ["WarningTitle"] = "警告",
            }
        };

        public static void SetLanguage(string lang)
        {
            if (lang != "en" && lang != "zh") lang = "en";
            CurrentLanguage = lang;
        }

        public static string Get(string key)
        {
            if (Translations.TryGetValue(CurrentLanguage, out var dict) && dict.TryGetValue(key, out var value))
                return value;
            if (Translations["en"].TryGetValue(key, out var fallback))
                return fallback;
            return key;
        }

        public static string Format(string key, params object[] args)
        {
            return string.Format(Get(key), args);
        }
    }
}
