using UnityEngine;

namespace Assets.Scripts.UI
{
    public sealed class PersistentRoot : MonoBehaviour
    {
        private static PersistentRoot _instance;

        private void Awake()
        {
            if (_instance != null)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            PersistentRegistry.Register(gameObject);
        }
    }
}
