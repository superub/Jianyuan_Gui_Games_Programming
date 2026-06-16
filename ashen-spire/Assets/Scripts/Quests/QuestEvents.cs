using System;

public static class QuestEvents
{
    public static event Action<string> NpcTalked;
    public static event Action<string> EnemyKilled;
    public static event Action<string> BossDefeated;

    public static void ReportNpcTalked(string npcId)
    {
        if (!string.IsNullOrWhiteSpace(npcId))
        {
            NpcTalked?.Invoke(npcId);
        }
    }

    public static void ReportEnemyKilled(string enemyId)
    {
        if (!string.IsNullOrWhiteSpace(enemyId))
        {
            EnemyKilled?.Invoke(enemyId);
        }
    }

    public static void ReportBossDefeated(string bossId)
    {
        if (!string.IsNullOrWhiteSpace(bossId))
        {
            BossDefeated?.Invoke(bossId);
        }
    }
}
