public enum PlayerClassType { Scout = 0, Engineer = 1, Tank = 2 }

public static class PlayerClassRegistry
{
    public const string PrefKey = "SelectedClass";

    public static PlayerClassType Current =>
        (PlayerClassType)UnityEngine.PlayerPrefs.GetInt(PrefKey, 0);

    public static void Set(PlayerClassType type) =>
        UnityEngine.PlayerPrefs.SetInt(PrefKey, (int)type);

    public static float GetMaxHP(PlayerClassType t) =>
        t == PlayerClassType.Scout ? 60f : t == PlayerClassType.Tank ? 120f : 80f;

    public static float GetMaxO2(PlayerClassType t) => 100f;

    public static float GetSpeed(PlayerClassType t) =>
        t == PlayerClassType.Scout ? 6.0f : t == PlayerClassType.Tank ? 3.5f : 4.5f;

    public static float GetO2DrainMultiplier(PlayerClassType t) =>
        t == PlayerClassType.Engineer ? 0.7f : t == PlayerClassType.Tank ? 1.3f : 1.0f;

    public static string GetDisplayName(PlayerClassType t) =>
        t == PlayerClassType.Scout ? "SCOUT" : t == PlayerClassType.Tank ? "TANK" : "ENGINEER";

    public static string GetDescription(PlayerClassType t) => t switch
    {
        PlayerClassType.Scout    => "FAST  |  FRAGILE\nSpeed ×1.4 — HP 60 — Standard O2",
        PlayerClassType.Engineer => "BALANCED\nSpeed ×1.0 — HP 80 — O2 drain ×0.7",
        PlayerClassType.Tank     => "SLOW  |  DURABLE\nSpeed ×0.75 — HP 120 — O2 drain ×1.3",
        _                        => ""
    };
}
