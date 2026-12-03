using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoAndTheBells.World
{
    [CreateAssetMenu(menuName = "Ho and the Bells/Island Destinations")]
    public sealed class IslandDestinations : ScriptableObject
    {
        [Serializable] public sealed class Destination
        {
            public string id, displayName, scenePath;
            public bool unlocked;
            public string requiredGem;
            [Range(1, 3)] public int relicCubes = 1;
            public Color relicColor = Color.cyan;
            public string lockedMessage = "Relíquia ainda não encontrada";
            public bool Visible=>!CampaignStore.Active || (id!="test" && id!="island3");
            public bool IsUnlocked=>string.IsNullOrEmpty(requiredGem)?unlocked:GemProgress.Has(requiredGem);
            public string Status=>IsUnlocked && string.IsNullOrEmpty(scenePath)?"Joia obtida · Fase ainda em construção":lockedMessage;
            public bool CanTravel => IsUnlocked && !string.IsNullOrEmpty(scenePath) && Application.CanStreamedLevelBeLoaded(scenePath);
        }
        public Destination[] destinations = new Destination[0];
    }

    public static class IslandTravel
    {
        public const string BaseScene = "Assets/Scenes/BaseIsland.unity";
        public const string TestScene = "Assets/Scenes/SampleScene.unity";
        public const string LevelOneScene = "Assets/Scenes/IslandOne.unity";
        public const string LevelTwoScene = "Assets/Scenes/IslandTwo.unity";
        public const string TempleScene = "Assets/Scenes/Temple.unity";
        private static string pendingScene;
        private static int pendingLives = 7;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { pendingScene = null; pendingLives = 7; }
        public static bool IsArriving => pendingScene == SceneManager.GetActiveScene().path;
        public static bool Load(string scenePath, int lives = 7)
        {
            if (string.IsNullOrEmpty(scenePath) || !Application.CanStreamedLevelBeLoaded(scenePath)) return false;
            pendingScene = scenePath; pendingLives = lives;
            Time.timeScale = 1; AudioListener.pause = false;
            SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Single);
            return true;
        }
        public static int ConsumeArrival()
        {
            int lives = pendingLives; pendingScene = null; pendingLives = 7;
            return lives;
        }
    }
}
