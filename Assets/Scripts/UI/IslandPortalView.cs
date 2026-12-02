using System;
using HoAndTheBells.World;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace HoAndTheBells.UI
{
    public sealed class IslandPortalView : MonoBehaviour
    {
        [SerializeField] private Text prompt, destinationName, availability;
        [SerializeField] private GameObject selectionPanel;
        [SerializeField] private Button previous, next, travel, close;
        [SerializeField] private CanvasGroup fade;
        public float Fade { get => fade.alpha; set => fade.alpha = value; }
        public void Initialize(Action<int> select, Action confirm, Action cancel)
        {
            previous.onClick.AddListener(() => select(-1)); next.onClick.AddListener(() => select(1));
            travel.onClick.AddListener(() => confirm()); close.onClick.AddListener(() => cancel());
            selectionPanel.SetActive(false); SetPrompt(false);
        }
        public void SetPrompt(bool visible) => prompt.gameObject.SetActive(visible);
        public void Show(IslandDestinations.Destination destination, bool currentScene)
        {
            SetPrompt(false); selectionPanel.SetActive(true);
            destinationName.text = destination.displayName;
            availability.text = currentScene ? "Você está nesta ilha" : destination.CanTravel ? "Destino liberado" : destination.lockedMessage;
            travel.interactable = destination.CanTravel && !currentScene;
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
                EventSystem.current.SetSelectedGameObject(next.gameObject);
        }
        public void Hide()
        {
            if (selectionPanel != null) selectionPanel.SetActive(false);
            if (prompt != null) SetPrompt(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }
    }
}
