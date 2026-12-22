using UnityEngine;
using Universal.SteamWorks;

namespace Universal.Tests
{
    public class SteamAchievementManagerTest1 : MonoBehaviour
    {
        [SerializeField] private StubSO stubSO;
        private SteamAchievementManager _manager;
        public SteamAchievementManager Manager => _manager != null ? _manager : _manager = SteamAchievementManager.Instance;

        private void OnGUI()
        {
            Rect buttonRect1 = new Rect(10, 10, 400, 50);
            if (GUI.Button(buttonRect1, "UnlockAchievement"))
            {
                var s = stubSO.other.steamAchievementManagerTest;
                string achievementId = s.achievementId;

                Manager.UnlockAchievement(achievementId);

                Debug.Log($"[テスト] UnlockAchievement を実行しました");
            }

            Rect buttonRect2 = new Rect(10, 70, 400, 50);
            if (GUI.Button(buttonRect2, "SaveStats"))
            {
                Manager.SaveStats();

                Debug.Log($"[テスト] SaveStats を実行しました");
            }
        }
    }
}
