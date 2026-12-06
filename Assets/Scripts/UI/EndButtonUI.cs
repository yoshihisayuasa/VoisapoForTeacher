using Assets.Scripts.Domain.ValueObjects;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Assets.Scripts.UI
{
    public sealed class EndButtonUI : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private string _roomIdSceneName = "RoomID";

        private void Start()
        {
            _button.onClick.AddListener(OnClicked);
        }

        private void OnClicked()
        {
            // イヤホンモードと自動キー変更はアプリ寿命の状態なので、レッスンを終えるここで戻す。
            // イヤホンモードを残すと次のレッスンに持ち越され、生徒が入室した瞬間に先生側で伴奏が鳴り始める。
            // 自動キー変更を残すと、次のレッスンも移調が有効なまま始まり、入室した生徒にも再送される。
            // 生徒の一時的な退室では戻さない。
            EarphoneModeManager.Instance.SetMode(false);
            AutoKeyChangeManager.Instance.SetState(AutoKeyChangeState.None);

            PersistentRegistry.DestroyAll();
            SceneManager.LoadScene(_roomIdSceneName);
        }
    }
}
