using System;
using System.Collections.Generic;
using System.Linq;

namespace SparkForge.Core.ReferenceData;

public sealed record AuraKeyReference(string Value, string Label, string Description)
{
    public string SearchText => $"{Label} {Description} {Value}";
}

public sealed record AccessoryReference(
    string Name,
    string Id,
    bool IsDevelopmentOnly = false,
    string Notes = "");

public static class KnownAuraKeys
{
    public static IReadOnlyList<AuraKeyReference> All { get; } = Array.AsReadOnly(
        new[]
        {
            Aura(
                "汎用オーラレベル１",
                "General-purpose aura Lv. 1",
                "Basic character outline."),
            Aura(
                "汎用オーラレベル２",
                "General-purpose aura Lv. 2",
                "Basic outline with flame effects."),
            Aura(
                "汎用オーラレベル３",
                "General-purpose aura Lv. 3",
                "Basic outline with larger flame effects; the reference notes an accompanying sound effect."),
            Aura(
                "汎用オーラレベル４",
                "General-purpose aura Lv. 4",
                "Basic outline with smaller flame effects; the reference tentatively notes a lightning sound effect."),
            Aura(
                "演出用オーラ停止",
                "Cinematic aura off",
                "Stops or hides the cinematic aura effect."),
            Aura(
                "演出用オーラレベル1",
                "Cinematic aura Lv. 1",
                "Basic character outline."),
            Aura(
                "DSオーラレベル",
                "DS aura level",
                "Basic character outline. The source does not expand the DS abbreviation."),
            Aura(
                "CGオーラレベル",
                "CG aura level",
                "Basic character outline. The source does not expand the CG abbreviation."),
            Aura(
                "演出用オーラレベル2",
                "Cinematic aura Lv. 2",
                "Body flame effect with the front of the character shaded."),
            Aura(
                "演出用オーラレベル3",
                "Cinematic aura Lv. 3",
                "Large body flame effect with the front of the character shaded."),
            Aura(
                "ギャリック用チャージオーラ",
                "Galick Gun charging aura",
                "Charging effect used for Galick Gun."),
            Aura(
                "ギャリック用発射中オーラ",
                "Galick Gun firing aura",
                "Firing effect used for Galick Gun."),
            Aura(
                "シルエット表示オーラ1",
                "Silhouette display aura 1",
                "No visible effect was reported in the reference."),
            Aura(
                "キャラセレ用オーラ",
                "Character-select aura",
                "Body flame effect with front shading and an accompanying sound effect."),
            Aura(
                "一人称用オーラ",
                "First-person aura",
                "No visible effect was reported in the reference."),
            Aura(
                "特殊常時オーラ",
                "Special persistent aura",
                "Persistent body flame effect with front shading and an accompanying sound effect."),
            Aura(
                "変身後オーラ",
                "Post-transformation aura",
                "Basic outline with lightning and a prominent accompanying sound effect."),
            Aura(
                "変身解除オーラ",
                "De-transformation aura",
                "Tall flame effect with a louder accompanying sound effect."),
            Aura(
                "イベント（タイムスライス）汎用オーラレベル1",
                "Time-slice event aura Lv. 1",
                "Basic character outline."),
            Aura(
                "イベント（タイムスライス）汎用オーラレベル2",
                "Time-slice event aura Lv. 2",
                "Basic outline with flame effects and front shading."),
            Aura(
                "イベント（タイムスライス）汎用オーラレベル3",
                "Time-slice event aura Lv. 3",
                "Short flame effect beginning around the torso, with an accompanying sound effect."),
            Aura(
                "イベント（タイムスライス）汎用オーラレベル4",
                "Time-slice event aura Lv. 4",
                "Small flames with flowing sand-like particles; the reference notes a lightning sound effect."),
            Aura(
                "イベント（タイムスライス）DSオーラレベル",
                "Time-slice event DS aura",
                "Flowing particle effect without the flame layer."),
            Aura(
                "イベント（タイムスライス）CGオーラレベル",
                "Time-slice event CG aura",
                "Basic character outline."),
            Aura(
                "特殊常時スパークLV2",
                "Special persistent Sparking Lv. 2",
                "Persistent Super Saiyan 2-style lightning."),
            Aura(
                "特殊常時スパークLV3",
                "Special persistent Sparking Lv. 3",
                "Persistent Super Saiyan 3-style lightning."),
            Aura(
                "デモ用CGオーラレベル",
                "Demo CG aura level",
                "Basic character outline."),
            Aura(
                "デモ用アウトラインのみ（リムライト無し）",
                "Demo outline only (no rim light)",
                "Basic outline without rim lighting."),
            Aura(
                "演出用オーラレベル3(NULLアタッチ)",
                "Cinematic aura Lv. 3 (NULL attachment)",
                "The reference provides no visual description for this attachment variant."),
            Aura(
                "汎用オーラレベル３(Waist_Aurアタッチ）",
                "General-purpose aura Lv. 3 (Waist_Aur attachment)",
                "The reference provides no visual description for this attachment variant."),
            Aura(
                "汎用オーラレベル３(位置回転NULLアタッチ）",
                "General-purpose aura Lv. 3 (position/rotation NULL attachment)",
                "The reference provides no visual description for this attachment variant.")
        });

    public static AuraKeyReference? Find(string? value)
    {
        return All.FirstOrDefault(item => item.Value.Equals(value, StringComparison.Ordinal));
    }

    private static AuraKeyReference Aura(string value, string label, string description)
    {
        return new AuraKeyReference(value, $"{label} — {description} · {value}", description);
    }
}

public static class KnownAccessories
{
    public static IReadOnlyList<AccessoryReference> All { get; } = Array.AsReadOnly(
        new[]
        {
            new AccessoryReference("Classic Scouter", "00_1_1000"),
            new AccessoryReference("Modern Scouter", "00_1_1001"),
            new AccessoryReference("Sunglasses", "00_1_1003"),
            new AccessoryReference("Halo", "00_1_1004"),
            new AccessoryReference(
                "Zamasu Potara",
                "00_1_1005",
                IsDevelopmentOnly: true,
                Notes: "Marked development-only in the reference."),
            new AccessoryReference(
                "Goku Black Potara",
                "00_1_1006",
                IsDevelopmentOnly: true,
                Notes: "Marked development-only in the reference."),
            new AccessoryReference("V Jump Aura", "00_1_1007"),
            new AccessoryReference(
                "Kale",
                "00_1_1008",
                IsDevelopmentOnly: true,
                Notes: "Marked development-only in the reference.")
        });
}
