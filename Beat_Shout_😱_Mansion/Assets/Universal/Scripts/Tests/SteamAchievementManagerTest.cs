using UnityEngine;
using Universal.SteamWorks;

namespace Universal.Tests
{
    public class SteamAchievementManagerTest : MonoBehaviour
    {
        [SerializeField] private StubSO stubSO;
        private SteamAchievementManager _manager;
        public SteamAchievementManager Manager => _manager != null ? _manager : _manager = SteamAchievementManager.Instance;

        private void OnGUI()
        {
            Rect buttonRect1 = new Rect(10, 10, 400, 50);
            if (GUI.Button(buttonRect1, "AddEnemyKill"))
            {
                Manager.AddEnemyKill();

                Debug.Log($"[テスト] AddEnemyKill を実行しました");
            }

            Rect buttonRect2 = new Rect(10, 70, 400, 50);
            if (GUI.Button(buttonRect2, "AddHideAndSeekSuccess"))
            {
                Manager.AddHideAndSeekSuccess();

                Debug.Log($"[テスト] AddHideAndSeekSuccess を実行しました");
            }

            Rect buttonRect3 = new Rect(10, 130, 400, 50);
            if (GUI.Button(buttonRect3, "AddRhythmBadCount"))
            {
                Manager.AddRhythmBadCount();

                Debug.Log($"[テスト] AddRhythmBadCount を実行しました");
            }

            Rect buttonRect4 = new Rect(10, 190, 400, 50);
            if (GUI.Button(buttonRect4, "AddShoutCount"))
            {
                Manager.AddShoutCount();

                Debug.Log($"[テスト] AddShoutCount を実行しました");
            }

            Rect buttonRect5 = new Rect(10, 250, 400, 50);
            if (GUI.Button(buttonRect5, "CheckAllAchievements"))
            {
                Manager.CheckAllAchievements();

                Debug.Log($"[テスト] CheckAllAchievements を実行しました");
            }

            Rect buttonRect6 = new Rect(10, 310, 400, 50);
            if (GUI.Button(buttonRect6, "CheckFullHpClear"))
            {
                var s = stubSO.other.steamAchievementManagerTest;
                int currentHp = s.currentHp, maxHp = s.maxHp;

                Manager.CheckFullHpClear(currentHp, maxHp);

                Debug.Log($"[テスト] CheckFullHpClear を実行しました");
            }

            Rect buttonRect7 = new Rect(10, 370, 400, 50);
            if (GUI.Button(buttonRect7, "CheckQuickGhostDiscovery"))
            {
                Manager.CheckQuickGhostDiscovery();

                Debug.Log($"[テスト] CheckQuickGhostDiscovery を実行しました");
            }

            Rect buttonRect8 = new Rect(10, 430, 400, 50);
            if (GUI.Button(buttonRect8, "CheckQuickStageClear"))
            {
                Manager.CheckQuickStageClear();

                Debug.Log($"[テスト] CheckQuickStageClear を実行しました");
            }

            Rect buttonRect9 = new Rect(10, 490, 400, 50);
            if (GUI.Button(buttonRect9, "CheckShoutMaxOver"))
            {
                var s = stubSO.other.steamAchievementManagerTest;
                float shoutValue = s.shoutValue, maxValue = s.maxValue;

                Manager.CheckShoutMaxOver(shoutValue, maxValue);

                Debug.Log($"[テスト] CheckShoutMaxOver を実行しました");
            }

            Rect buttonRect10 = new Rect(10, 550, 400, 50);
            if (GUI.Button(buttonRect10, "OnGameClear"))
            {
                Manager.OnGameClear();

                Debug.Log($"[テスト] OnGameClear を実行しました");
            }

            Rect buttonRect11 = new Rect(10, 610, 400, 50);
            if (GUI.Button(buttonRect11, "OnRhythmPartClear"))
            {
                Manager.OnRhythmPartClear();

                Debug.Log($"[テスト] OnRhythmPartClear を実行しました");
            }

            Rect buttonRect12 = new Rect(10, 670, 400, 50);
            if (GUI.Button(buttonRect12, "OnStageStart"))
            {
                Manager.OnStageStart();

                Debug.Log($"[テスト] OnStageStart を実行しました");
            }

            Rect buttonRect13 = new Rect(10, 730, 400, 50);
            if (GUI.Button(buttonRect13, "OnTutorialClear"))
            {
                Manager.OnTutorialClear();

                Debug.Log($"[テスト] OnTutorialClear を実行しました");
            }

            Rect buttonRect14 = new Rect(10, 790, 400, 50);
            if (GUI.Button(buttonRect14, "RegisterDefeatedGhostType"))
            {
                var s = stubSO.other.steamAchievementManagerTest;
                var ghost = s.ghosts[0];
                string ghostTypeId = ghost.ghostTypeId;
                int totalGhostTypes = ghost.totalGhostTypes;

                Manager.RegisterDefeatedGhostType(ghostTypeId, totalGhostTypes);

                Debug.Log($"[テスト] RegisterDefeatedGhostType を実行しました");
            }

            Rect buttonRect15 = new Rect(10, 850, 400, 50);
            if (GUI.Button(buttonRect15, "RegisterDefeatedGhostType 2回目"))
            {
                var s = stubSO.other.steamAchievementManagerTest;
                var ghost = s.ghosts[1];
                string ghostTypeId = ghost.ghostTypeId;
                int totalGhostTypes = ghost.totalGhostTypes;

                Manager.RegisterDefeatedGhostType(ghostTypeId, totalGhostTypes);

                Debug.Log($"[テスト] RegisterDefeatedGhostType 2回目 を実行しました");
            }

            Rect buttonRect16 = new Rect(10, 910, 400, 50);
            if (GUI.Button(buttonRect16, "ResetHideAndSeekStreak"))
            {
                Manager.ResetHideAndSeekStreak();

                Debug.Log($"[テスト] ResetHideAndSeekStreak を実行しました");
            }

            Rect buttonRect17 = new Rect(10, 970, 400, 50);
            if (GUI.Button(buttonRect17, "ResetRhythmBadCount"))
            {
                Manager.ResetRhythmBadCount();

                Debug.Log($"[テスト] ResetRhythmBadCount を実行しました");
            }
        }
    }
}
