using Assets.Scripts.UI.Modal;
using UnityEngine;

namespace Assets.Scripts.UI
{
    public sealed class SettingsButton : MonoBehaviour
    {
        [SerializeField]
        private string _settingsModalResourcePath;

        public void OnClick()
        {
            MainModalContainer.Current.Push(_settingsModalResourcePath, true);
        }
    }
}
