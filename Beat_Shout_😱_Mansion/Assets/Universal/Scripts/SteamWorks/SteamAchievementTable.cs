using UnityEngine;

namespace Universal.SteamWorks
{
    /// <summary>
    /// SteamWorks実績解除テーブル
    /// </summary>
    [CreateAssetMenu(fileName = "SteamAchievementTable", menuName = "Scriptable Objects/SteamAchievementTable")]
    public class SteamAchievementTable : ScriptableObject
    {
        /// <summary>初期化処理時に実績ステータスをリセットする</summary>
        public bool isAlwaysResetAllStatsInitialized;
    }
}
