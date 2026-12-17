public static class GameData
{
    public static float TimeRemaining = 180f;
    public static float MaxTime = 180f;
    public static int GeneratorsFixed = 0;
    public static int TotalGenerators = 3;
    public static bool IsExitOpen = false;
    public static float CurrentDangerLevel = 0f;
    public static int ActiveWeaponIndex = 0;
    public static bool IsVictory = false;

    public static void Reset()
    {
        TimeRemaining = 180f;
        MaxTime = 180f;
        GeneratorsFixed = 0;
        TotalGenerators = 3;
        IsExitOpen = false;
        CurrentDangerLevel = 0f;
        ActiveWeaponIndex = 0;
        IsVictory = false;
    }
}
