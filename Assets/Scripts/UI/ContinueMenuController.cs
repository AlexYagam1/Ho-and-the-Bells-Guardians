using HoAndTheBells.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HoAndTheBells.UI
{
    public sealed class ContinueMenuController : MonoBehaviour
    {
        [SerializeField] private AdventurePlayerInput input;
        [SerializeField] private GameObject panel;
        [SerializeField] private Button restartButton;
        [SerializeField] private Text status;
        [SerializeField] private string baseScene = "Assets/Scenes/SampleScene.unity";
        [SerializeField] private string menuScene = "Assets/Scenes/MainMenu.unity";
        private float previousScale;
        private bool previousAudioPause, loading;
        public bool Showing { get; private set; }
        public string BaseScene => baseScene;
        public string MenuScene => menuScene;
        private void Awake() => panel.SetActive(false);

        public void Open()
        {
            if (Showing) return;
            previousScale = Time.timeScale; previousAudioPause = AudioListener.pause;
            Showing = true;
            input.SetControlEnabled(false);
            Time.timeScale = 0; AudioListener.pause = true;
            panel.SetActive(true);
            status.text = "Escolha como continuar sua aventura.";
            EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
        }
        public void RestartPhase() => Load(SceneManager.GetActiveScene().path);
        public void ReturnToBase() => Load(baseScene);
        public void ReturnToMenu() => Load(menuScene);
        private void Load(string path)
        {
            if (!Showing || loading) return;
            if (!Application.CanStreamedLevelBeLoaded(path))
            { status.text = "Este destino não está disponível no build."; return; }
            loading = true;
            input.SetSceneTransitionActive();
            HoAndTheBells.Party.PartySession.RestoreTeam();
            foreach (var button in panel.GetComponentsInChildren<Button>()) button.interactable = false;
            status.text = "Carregando…";
            RestoreTime();
            SceneManager.LoadSceneAsync(path, LoadSceneMode.Single);
        }
        private void RestoreTime()
        {
            if (!Showing) return;
            Time.timeScale = previousScale; AudioListener.pause = previousAudioPause;
            Showing = false;
        }
        private void OnDisable() => RestoreTime();
    }
}
