using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using HoAndTheBells.UI;
using System.Linq;

void Check(bool value, string message)
{
    if (!value) throw new System.Exception(message);
}
var menu = Object.FindAnyObjectByType<MainMenuController>();
Check(Application.isPlaying && menu != null, "Menu must be playing.");
menu.ShowMain();
Canvas.ForceUpdateCanvases();
var buttons = menu.GetComponentsInChildren<Button>(true);
Button Find(string name) => buttons.Single(b => b.name == name);
Check(Cursor.visible && Cursor.lockState == CursorLockMode.None, "Menu cursor must be free.");
Check(EventSystem.current.currentSelectedGameObject == Find("Jogar").gameObject, "Initial focus missing.");
Check(Object.FindAnyObjectByType<InputSystemUIInputModule>() != null, "Input System module missing.");
foreach (string name in new[] { "Opções · em breve", "Créditos · em breve", "Modo normal · em breve" })
    Check(!Find(name).interactable, name + " must be disabled.");
Check(menu.GetComponentsInChildren<Text>(true).Any(t => t.text == "Ho & Grão"), "Title missing.");
Check(menu.GetComponentsInChildren<Text>(true).Any(t => t.text == "e os guardiões dos guizos"), "Subtitle missing.");
Check(menu.GetComponentsInChildren<RawImage>().Single().texture != null, "Background missing.");
ExecuteEvents.Execute(Find("Jogar").gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
Canvas.ForceUpdateCanvases();
Check(Find("Modo teste").gameObject.activeInHierarchy, "Play must open mode selection.");
Check(!Find("Jogar").gameObject.activeInHierarchy, "Main screen must close.");
Check(EventSystem.current.currentSelectedGameObject == Find("Modo teste").gameObject, "Mode focus missing.");
Check(Find("Modo teste").FindSelectableOnDown() == Find("Voltar"), "Navigation must skip normal mode.");
ExecuteEvents.Execute(Find("Voltar").gameObject,
    new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
Canvas.ForceUpdateCanvases();
Check(Find("Jogar").gameObject.activeInHierarchy, "Back must restore main screen.");
Check(Find("Jogar").FindSelectableOnDown() == Find("Sair"), "Navigation must skip disabled buttons.");
Check(Application.CanStreamedLevelBeLoaded("Assets/Scenes/SampleScene.unity"), "Test map missing from build.");
Check(UnityEditor.EditorBuildSettings.scenes[0].path == "Assets/Scenes/MainMenu.unity", "Menu must be first build scene.");
return new { result = "PASS", frame = Time.frameCount, checks = "labels, background, cursor, disabled states, submit, pointer click, focus, navigation, build scenes" };
