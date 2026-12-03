using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HoAndTheBells.UI
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject modePanel;
        [SerializeField] private Button playButton;
        [SerializeField] private Button testButton;
        [SerializeField] private Text statusText;
        [SerializeField] private RectTransform safeArea;
        [SerializeField] private string testScene = "Assets/Scenes/SampleScene.unity";
        private bool loading;
        private Rect lastSafeArea;

        private void Start()
        {
            HoAndTheBells.Party.PartySession.EndRun();
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ShowMain();
        }

        private void Update()
        {
            if(SettingsMenu.IsOpen)return;
            if (safeArea != null && lastSafeArea != Screen.safeArea)
            {
                lastSafeArea = Screen.safeArea;
                safeArea.anchorMin = lastSafeArea.position / new Vector2(Screen.width, Screen.height);
                safeArea.anchorMax = (lastSafeArea.position + lastSafeArea.size) /
                    new Vector2(Screen.width, Screen.height);
            }
            bool back = Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                Gamepad.current?.buttonEast.wasPressedThisFrame == true;
            if (back && !loading && modePanel.activeSelf) ShowMain();
        }

        public void ShowMain()
        {
            if (loading) return;
            mainPanel.SetActive(true);
            modePanel.SetActive(false);
            statusText.text = "Uma aventura está prestes a começar.";
            EventSystem.current.SetSelectedGameObject(playButton.gameObject);
        }

        public void ShowModes()
        {
            if (loading) return;
            mainPanel.SetActive(false);
            modePanel.SetActive(true);
            statusText.text = "Escolha como quer jogar.";
            EventSystem.current.SetSelectedGameObject(testButton.gameObject);
        }

        public void PlayTest()
        {
            if (loading) return;
            if (!Application.CanStreamedLevelBeLoaded(testScene))
            {
                statusText.text = "O mapa de testes não está disponível neste build.";
                return;
            }
            loading = true;
            foreach (var button in GetComponentsInChildren<Button>(true)) button.interactable = false;
            statusText.text = "Carregando o modo teste…";
            SceneManager.LoadSceneAsync(testScene, LoadSceneMode.Single);
        }

        public void Quit()
        {
            if (loading) return;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
