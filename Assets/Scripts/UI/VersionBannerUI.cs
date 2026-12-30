using R3;
using UnityEngine;

namespace Assets.Scripts.UI
{
    public sealed class VersionBannerUI : MonoBehaviour
    {
        [SerializeField] private VersionObserver _observer;

        private void Start()
        {
            gameObject.SetActive(false);

            _observer.OnPeerVersionOutdated
                .Subscribe(isOutdated => gameObject.SetActive(isOutdated))
                .AddTo(this);
        }
    }
}
