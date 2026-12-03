using UnityEngine;
using UnityEngine.UI;

namespace HoAndTheBells.UI
{
    public sealed class SettingsLauncher : MonoBehaviour
    {
        public SettingsMenu menu;
        private void Awake() => GetComponent<Button>().onClick.AddListener(()=>menu.Open());
    }
}
