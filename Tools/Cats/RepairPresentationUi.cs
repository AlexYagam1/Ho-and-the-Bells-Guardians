using System.Linq;
using HoAndTheBells.UI;
using HoAndTheBells.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static class RepairPresentationUi
{
    public static void Run()
    {
        foreach(string name in new[]{"SampleScene","BaseIsland","MainMenu"})
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            var settings=Object.FindAnyObjectByType<SettingsMenu>();
            var overlay=settings.transform.Find("Settings Overlay");var image=overlay.GetComponent<Image>();var color=image.color;color.a=1;image.color=color;
            var area=overlay.Find("Safe Settings");var safe=overlay.Find("Settings Safe Area");
            if(!safe)
            {
                safe=GameUi.Node("Settings Safe Area",overlay,Vector2.zero,Vector2.one);safe.gameObject.AddComponent<HudSafeArea>();
                area.SetParent(safe,false);
            }
            foreach(var slider in settings.GetComponentsInChildren<Slider>(true))
            {
                var handle=slider.handleRect;var track=(RectTransform)handle.parent;track.anchorMin=new Vector2(.015f,.35f);track.anchorMax=new Vector2(.985f,.65f);
                handle.anchorMin=new Vector2(handle.anchorMin.x,0);handle.anchorMax=new Vector2(handle.anchorMax.x,1);handle.sizeDelta=new Vector2(18,10);
            }
            var picker=settings.GetComponentInChildren<HsvPickerGraphic>(true);picker.nextControl=settings.GetComponentsInChildren<Slider>(true).First(s=>s.name=="Matiz");
            var navigation=picker.GetComponent<Selectable>().navigation;navigation.mode=Navigation.Mode.None;picker.GetComponent<Selectable>().navigation=navigation;
            var pause=Object.FindAnyObjectByType<PauseMenuController>();
            if(pause)
            {
                var buttons=pause.GetComponentsInChildren<Button>(true).Where(b=>b.name.Contains("Configurações")).ToArray();
                var chosen=buttons.FirstOrDefault(b=>b.name.Contains("breve"))??buttons.First();
                foreach(var duplicate in buttons.Where(b=>b!=chosen))Object.DestroyImmediate(duplicate.gameObject);
                var resume=(Button)new SerializedObject(pause).FindProperty("resumeButton").objectReferenceValue;
                chosen.name="Configurações";chosen.interactable=true;chosen.onClick=new Button.ButtonClickedEvent();
                chosen.transform.SetSiblingIndex(resume.transform.GetSiblingIndex()+1);chosen.GetComponentInChildren<Text>().text="Configurações";chosen.GetComponentInChildren<Text>().color=GameUi.Cream;
                var launch=PresentationSetup.Ensure<SettingsLauncher>(chosen.gameObject);launch.menu=settings;
                var outline=chosen.GetComponent<Outline>();if(outline){var tint=outline.effectColor;tint.a=.75f;outline.effectColor=tint;}
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
    }
}
