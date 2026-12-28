using UnityEngine;

namespace Universal.Tests
{
    [CreateAssetMenu(fileName = "StubSO", menuName = "Scriptable Objects/Universal/StubSO")]
    public class StubSO : ScriptableObject
    {
        public Other other;

        [System.Serializable]
        public class Other
        {
            public SteamAchievementManagerTest steamAchievementManagerTest;

            [System.Serializable]
            public class SteamAchievementManagerTest
            {
                public int currentHp;
                public int maxHp;
                public float shoutValue;
                public float maxValue;
                public Ghost[] ghosts;
                public string achievementId;

                [System.Serializable]
                public class Ghost
                {
                    public string ghostTypeId;
                    public int totalGhostTypes;
                }
            }
        }
    }
}
