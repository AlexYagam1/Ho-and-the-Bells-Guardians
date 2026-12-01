using HoAndTheBells.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HoAndTheBells.UI
{
    // Runs after input clears the Escape frame and before look/motor consume it.
    [DefaultExecutionOrder(-175)]
    public sealed class PauseMenuController : MonoBehaviour
    {
        [SerializeField] private AdventurePlayerMotor player;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Text statusText;
        [SerializeField] private string menuScene = "Assets/Scenes/MainMenu.unity";
        private AdventurePlayerInput input;
        private Vector3 spawnPosition;
        private Quaternion spawnRotation;
        private float previousTimeScale;
        private bool previousAudioPause;
        private bool loading;
        public bool IsPaused { get; private set; }
        public Vector3 SpawnPosition => spawnPosition;

        private void Awake()
        {
            input = player.GetComponent<AdventurePlayerInput>();
            spawnPosition = player.transform.position;
            spawnRotation = player.transform.rotation;
            pausePanel.SetActive(false);
        }

        private void Update()
        {
            if (!Application.isFocused || loading) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                if (IsPaused) Resume();
                else Pause();
            }
        }

        public void Pause()
        {
            if (IsPaused || loading) return;
            previousTimeScale = Time.timeScale;
            previousAudioPause = AudioListener.pause;
            IsPaused = true;
            // Only gate input: stopping the motor would reset a climb or jump on resume.
            input.SetControlEnabled(false);
            Time.timeScale = 0f;
            AudioListener.pause = true;
            pausePanel.SetActive(true);
            statusText.text = "Esc para continuar a aventura";
            EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
        }

        public void Resume()
        {
            if (!IsPaused || loading) return;
            RestorePauseState();
            pausePanel.SetActive(false);
            EventSystem.current.SetSelectedGameObject(null);
            input.SetControlEnabled(true);
        }

        public void ReturnToBase()
        {
            if (!IsPaused || loading) return;
            FindAnyObjectByType<HoAndTheBells.NPC.CatDialogueController>()?.Abort();
            player.ResetToPose(spawnPosition, spawnRotation);
            Resume();
        }

        public void ReturnToMenu()
        {
            if (!IsPaused || loading) return;
            if (!Application.CanStreamedLevelBeLoaded(menuScene))
            {
                statusText.text = "O menu inicial não está disponível neste build.";
                return;
            }
            loading = true;
            FindAnyObjectByType<HoAndTheBells.NPC.CatDialogueController>()?.Abort();
            foreach (var button in pausePanel.GetComponentsInChildren<Button>()) button.interactable = false;
            statusText.text = "Voltando ao menu inicial…";
            RestorePauseState();
            // Keep gameplay input blocked while the scene transition completes.
            SceneManager.LoadSceneAsync(menuScene, LoadSceneMode.Single);
        }

        private void RestorePauseState()
        {
            Time.timeScale = previousTimeScale;
            AudioListener.pause = previousAudioPause;
            IsPaused = false;
        }

        private void OnDisable()
        {
            if (!IsPaused) return;
            RestorePauseState();
            if (pausePanel != null) pausePanel.SetActive(false);
            if (input != null) input.SetControlEnabled(true);
        }
    }
}
