using UnityEngine;
using Steamworks;
using System.Collections.Generic;

namespace Universal.SteamWorks
{
    public class SteamAchievementManager : MonoBehaviour
    {
        /// <summary>SteamWorks実績解除テーブル</summary>
        [SerializeField] private SteamAchievementTable achievementTable;

        public static SteamAchievementManager Instance { get; private set; }

        // Steamコールバック
        private Callback<UserStatsReceived_t> statsReceived;
        private Callback<UserStatsStored_t> statsStored;

        // Steam実績・統計情報の状態
        private bool statsReady = false;
        private bool dirty = false;
        private bool storePending = false;

        // 統計情報
        private int totalKills = 0;
        private int totalShouts = 0;

        public bool IsReady => statsReady;
        public int TotalKills => totalKills;
        public int TotalShouts => totalShouts;

        // リズムパートのBAD回数   
        private int rhythmBadCount = 0;
        public int RhythmBadCount => rhythmBadCount;

        // かくれんぼ成功の連続回数
        private int hideAndSeekStreak = 0;
        public int HideAndSeekStreak => hideAndSeekStreak;

        // 撃退したおばけの種類
        private HashSet<string> defeatedGhostTypes = new HashSet<string>();
        public int DefeatedGhostTypeCount => defeatedGhostTypes.Count;

        // ステージ時間計測
        private double stageStartTime = 0.0;
        private bool stageTimerRunning = false;

        [Header("青いおばけもビックリ！の制限時間")]

        [Tooltip("条件①：ステージ開始からおばけ発見までの制限時間（秒）")]
        [SerializeField] private float quickGhostDiscoveryTime = 10f;

        [Tooltip("条件②：ステージ開始からステージクリアまでの制限時間（秒）")]
        [SerializeField] private float quickStageClearTime = 180f;

        // 全実績解除チェック対象
        // ALL_ACHIEVEMENTS自身は含めない
        private readonly string[] allAchievementIds =
        {
            SteamAchievementIds.GameClear,
            SteamAchievementIds.Enemy100,
            SteamAchievementIds.Shout50,
            SteamAchievementIds.TutorialClear,
            SteamAchievementIds.NoMissBeat,
            SteamAchievementIds.FullHpClear,
            SteamAchievementIds.HideAndSeek5,
            SteamAchievementIds.ShoutMaxOver,
            SteamAchievementIds.AllGhostTypes,
            SteamAchievementIds.BlueGhostSurprised
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            var table = achievementTable;

            if (!SteamManager.Initialized)
            {
                Debug.LogWarning("Steamが初期化されていません");
                return;
            }

            if (table.isAlwaysResetAllStatsInitialized)
            {
                if (!SteamUserStats.ResetAllStats(true))
                {
                    Debug.LogWarning($"実績統計のリセットに失敗しました");
                }
            }

            statsStored = Callback<UserStatsStored_t>.Create(OnStatsStored);

            LoadStatsDirectly();

            if (table.isAlwaysResetAllStatsInitialized)
            {
                dirty = true;
                SaveStats();
            }
        }

        private void LoadStatsDirectly()
        {
            // 以前 OnStatsReceived で行っていた読み込み処理をここに移す
            if (SteamUserStats.GetStat(SteamAchievementIds.TotalKills, out totalKills))
            {
                Debug.Log($"累計撃破数: {totalKills}");
            }
            else
            {
                Debug.LogWarning("TOTAL_KILLS の取得に失敗（まだ同期されていない可能性）");
            }

            if (SteamUserStats.GetStat(SteamAchievementIds.TotalShouts, out totalShouts))
            {
                Debug.Log($"累計シャウト数: {totalShouts}");
            }

            // 読み込み完了フラグを立てる
            statsReady = true;

            // 初回チェック
            CheckProgressAchievements();
            CheckAllAchievements();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            statsReceived?.Dispose();
            statsStored?.Dispose();
        }

        // ========================================
        // Steam統計情報の保存
        // ========================================
        public void SaveStats()
        {
            if (!statsReady || !dirty || storePending)
                return;

            // 保存要求中の変更と区別する
            dirty = false;
            storePending = true;

            SteamUserStats.SetStat(SteamAchievementIds.TotalKills, totalKills);

            SteamUserStats.SetStat(SteamAchievementIds.TotalShouts, totalShouts);

            if (!SteamUserStats.StoreStats())
            {
                storePending = false;
                dirty = true;

                Debug.LogWarning("Steam Stats保存要求失敗");
            }
            else
            {
                Debug.Log("Steam Stats保存要求送信");
            }
        }

        private void OnStatsStored(UserStatsStored_t callback)
        {
            if (callback.m_nGameID != SteamUtils.GetAppID().m_AppId)
                return;

            storePending = false;

            if (callback.m_eResult == EResult.k_EResultOK)
            {
                Debug.Log("Steam統計情報の保存完了");
                dirty = false;
            }
            else
            {
                Debug.LogWarning("Steam統計情報の保存に失敗しました：" + callback.m_eResult);
            }

            // 保存中に新しい変更が発生していた場合
            if (dirty)
            {
                SaveStats();
            }
        }

        // ========================================
        // 実績解除
        // ========================================
        public void UnlockAchievement(string achievementId)
        {
            if (!statsReady) return;

            bool isAchieved;

            if (!SteamUserStats.GetAchievement(achievementId, out isAchieved))
            {
                Debug.LogWarning("実績情報の取得に失敗しました：" + achievementId);
                return;
            }

            if (isAchieved) return;

            if (SteamUserStats.SetAchievement(achievementId))
            {
                dirty = true;

                Debug.Log("実績解除：" + achievementId);

                // 特別実績自身の解除では再チェックしない
                if (achievementId != SteamAchievementIds.AllAchievements)
                {
                    CheckAllAchievements();
                }

                SaveStats();
            }
            else
            {
                Debug.LogWarning("実績解除に失敗しました：" + achievementId);
            }
        }

        // ========================================
        // ビートシャウトマンション！
        // 全実績解除チェック
        // ========================================
        public void CheckAllAchievements()
        {
            if (!statsReady) return;

            foreach (string achievementId in allAchievementIds)
            {
                bool isAchieved;

                if (!SteamUserStats.GetAchievement(achievementId, out isAchieved))
                {
                    Debug.LogWarning("実績の取得に失敗しました：" + achievementId);
                    return;
                }

                // 1つでも未解除なら終了
                if (!isAchieved) return;
            }

            // 全実績解除済み
            bool isAllAchievementsUnlocked;

            if (!SteamUserStats.GetAchievement(SteamAchievementIds.AllAchievements, out isAllAchievementsUnlocked))
            {
                Debug.LogWarning("ビートシャウトマンション！の実績情報を取得できませんでした");
                return;
            }

            if (!isAllAchievementsUnlocked)
            {
                if (SteamUserStats.SetAchievement(SteamAchievementIds.AllAchievements))
                {
                    dirty = true;

                    Debug.Log("ビートシャウトマンション！実績解除！");
                    SaveStats();
                }
            }
        }

        // ========================================
        // 敵撃破数
        // ========================================
        public void AddEnemyKill()
        {
            if (!statsReady) return;

            int newCount = totalKills + 1;

            if (!SteamUserStats.SetStat(
                SteamAchievementIds.TotalKills, newCount))
            {
                Debug.LogError("撃破数更新失敗");
                return;
            }

            totalKills = newCount;
            dirty = true;

            Debug.Log($"累計撃破数: {totalKills}");

            CheckProgressAchievements();
            SaveStats();
        }

        // ========================================
        // シャウト回数
        // ========================================
        public void AddShoutCount()
        {
            if (!statsReady) return;

            int newCount = totalShouts + 1;

            if (!SteamUserStats.SetStat(
                SteamAchievementIds.TotalShouts, newCount))
            {
                Debug.LogError("シャウト回数更新失敗");
                return;
            }

            totalShouts = newCount;
            dirty = true;

            Debug.Log($"累計シャウト回数: {totalShouts}");

            CheckProgressAchievements();
            SaveStats();
        }

        // 実績解除条件の一括判定
        private void CheckProgressAchievements()
        {
            // 敵撃破実績
            if (totalKills >= 100)
                UnlockAchievement(SteamAchievementIds.Enemy100);

            // 節目で進捗通知
            if (totalKills == 10 || totalKills == 50)
            {
                // 変換時に裏返らないように負の値は0にする
                uint nCurProgress = (uint)totalKills;

                SteamUserStats.IndicateAchievementProgress(SteamAchievementIds.Enemy100, nCurProgress, 100);
            }

            // シャウト実績
            if (totalShouts >= 50)
            {
                UnlockAchievement(SteamAchievementIds.Shout50);
            }
        }

        // ========================================
        // チュートリアル・ゲームクリア
        // ========================================
        public void OnTutorialClear()
        {
            UnlockAchievement(SteamAchievementIds.TutorialClear);
            SaveStats();
        }

        public void OnGameClear()
        {
            UnlockAchievement(SteamAchievementIds.GameClear);
            SaveStats();
        }

        // 最大HPを維持した状態でステージクリアした場合
        public void CheckFullHpClear(int currentHp, int maxHp)
        {
            if (maxHp <= 0)
                return;

            if (currentHp == maxHp)
            {
                UnlockAchievement(SteamAchievementIds.FullHpClear);
                Debug.Log("怖いものなし！実績条件達成");
            }
        }

        // ========================================
        // リズムパート：BAD回数
        // ========================================

        // リズムパート開始時
        public void ResetRhythmBadCount()
        {
            rhythmBadCount = 0;
            Debug.Log("リズムパート開始：BAD回数リセット");
        }

        // BAD判定時
        public void AddRhythmBadCount()
        {
            rhythmBadCount++;
            Debug.Log($"リズムパートBAD回数: {rhythmBadCount}");
        }

        // リズムパートクリア時
        public void OnRhythmPartClear()
        {
            if (rhythmBadCount == 0)
            {
                UnlockAchievement(SteamAchievementIds.NoMissBeat);
                Debug.Log("ノリノリビート！実績条件達成");
            }

            SaveStats();
        }

        // ========================================
        // かくれんぼ成功の連続回数
        // ========================================

        // シャウトでおばけを発見し、リズムパートに突入した時
        public void AddHideAndSeekSuccess()
        {
            if (!statsReady) return;

            hideAndSeekStreak++;

            Debug.Log($"シャウト連続成功回数: {hideAndSeekStreak}");

            // 連続5回成功で実績解除
            if (hideAndSeekStreak >= 5)
            {
                UnlockAchievement(SteamAchievementIds.HideAndSeek5);
                SaveStats();
            }
        }

        // シャウトでおばけを発見できなかった時
        public void ResetHideAndSeekStreak()
        {
            hideAndSeekStreak = 0;
            Debug.Log("シャウト連続成功回数リセット");
        }

        // ========================================
        // シャウト値が最大値を超えた場合
        // ========================================
        public void CheckShoutMaxOver(float shoutValue, float maxValue)
        {
            if (shoutValue > maxValue)
            {
                UnlockAchievement(SteamAchievementIds.ShoutMaxOver);
                Debug.Log("ぎゃ〜〜〜！実績条件達成");
                SaveStats();
            }
        }

        // ========================================
        // 全種類のおばけを撃退
        // ========================================
        public void RegisterDefeatedGhostType(string ghostTypeId, int totalGhostTypes)
        {
            if (!statsReady) return;

            if (string.IsNullOrEmpty(ghostTypeId))
            {
                Debug.LogWarning("おばけの種類IDが設定されていません");
                return;
            }

            if (totalGhostTypes <= 0)
            {
                Debug.LogWarning("おばけの総種類数が不正です");
                return;
            }

            // 同じ種類は重複してカウントしない
            bool added = defeatedGhostTypes.Add(ghostTypeId);

            if (!added)
            {
                Debug.Log($"既に退治済みのおばけ: {ghostTypeId}");
                return;
            }

            Debug.Log($"退治したおばけの種類: {defeatedGhostTypes.Count}/{totalGhostTypes}");

            // 全種類を退治した場合
            if (defeatedGhostTypes.Count >= totalGhostTypes)
            {
                UnlockAchievement(SteamAchievementIds.AllGhostTypes);

                Debug.Log("ねないおばけ、だれだ？実績条件達成");

                SaveStats();
            }
        }

        // ========================================
        // 青いおばけもビックリ！
        // ========================================

        // ステージ開始
        public void OnStageStart()
        {
            stageStartTime = Time.timeAsDouble;
            stageTimerRunning = true;

            Debug.Log("ステージ開始：時間計測開始");
        }

        // 条件①：10秒以内におばけを発見
        public void CheckQuickGhostDiscovery()
        {
            if (!stageTimerRunning) return;

            double elapsedTime = Time.timeAsDouble - stageStartTime;

            Debug.Log("おばけ発見までの時間：" + elapsedTime.ToString("F2") + "秒");

            if (elapsedTime <= quickGhostDiscoveryTime)
            {
                UnlockAchievement(SteamAchievementIds.BlueGhostSurprised);

                Debug.Log("青いおばけもビックリ！条件①達成");

                SaveStats();
            }
        }

        // 条件②：180秒以内にステージクリア
        public void CheckQuickStageClear()
        {
            if (!stageTimerRunning) return;

            double elapsedTime = Time.timeAsDouble - stageStartTime;

            Debug.Log("ステージクリアまでの時間：" + elapsedTime.ToString("F2") + "秒");

            if (elapsedTime <= quickStageClearTime)
            {
                UnlockAchievement(SteamAchievementIds.BlueGhostSurprised);

                Debug.Log("青いおばけもビックリ！条件②達成");

                SaveStats();
            }

            // ステージクリア後は時間計測を終了
            stageTimerRunning = false;
        }

        // アプリ一時停止
        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                SaveStats();
            }
        }

        // アプリ終了
        private void OnApplicationQuit()
        {
            SaveStats();
        }
    }
}
