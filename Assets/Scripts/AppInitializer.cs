using Assets.Scripts;
using Assets.Scripts.Infrastructure;
using Assets.Scripts.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;

public sealed class AppInitializer : MonoBehaviour
{
    [SerializeField] private int _targetFrameRate = 60;

    // Unity は起動した直後にも OnApplicationPause(false) を呼ぶ。止まっていたところからの再開と見分けるために持つ。
    private bool _isPaused;

    private void Awake()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = _targetFrameRate;

        // レッスン中は画面を触らない時間が長く続くため、自動ロック（スリープ）を止める。
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        SpawnFakeEntitlementOverlay();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            _isPaused = true;
            SavePreferences();
            return;
        }

        if (_isPaused)
        {
            _isPaused = false;
            RecoverAudioOutput();
        }
    }

    /// <summary>
    /// 倍率や音量などの設定は変更のたびに PlayerPrefs へ反映するだけにして、ディスクへの書き込みはここでまとめて行う。
    /// PC は終了時に Unity が自動で保存するが、モバイルはバックグラウンド中に OS に終了されると
    /// 保存されないため、バックグラウンドへ回る時点で書き込む。
    /// </summary>
    private static void SavePreferences()
    {
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Android はバックグラウンド復帰後にオーディオ出力が戻らず、以降まったく音が鳴らなくなることがある。
    /// 再開した時点で現在の設定を入れ直し、オーディオシステムを作り直して復帰させる。
    /// フォーカスではなく一時停止を見るのは、通知シェードのような「バックグラウンドへ行っていない
    /// フォーカス喪失」でも Reset が走り、再生中の音を止めてしまうため。
    /// </summary>
    private static void RecoverAudioOutput()
    {
#if UNITY_ANDROID
        AudioSettings.Reset(AudioSettings.GetConfiguration());
#endif
    }

    /// <summary>
    /// 課金状態はプレミアム機能を持つ先生ビルドだけで使うため、生徒ビルドではストアへ照会しない。
    ///
    /// このコンポーネントはシーンに入るたびに作り直されるため、Awake ではなくアプリの起動時に一度だけ行う。
    /// Unity IAP はアプリ全体で1つの購入サービスを使い回す。ゲートウェイを作り直すと古いものも通知を受け続け、
    /// 同じ取引を二重に完了させようとして、支払い済みの購入が失敗扱いになる。
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitializeEntitlement()
    {
        if (!AppMode.IsTeacher)
        {
            return;
        }
        EntitlementManager.Instance.InitializeAsync(PurchaseGatewayFactory.Create()).Forget();
    }

    /// <summary>
    /// 課金状態の切り替え表示はシーンと一緒に破棄されるため、シーンに入るたびに出す。
    /// </summary>
    private static void SpawnFakeEntitlementOverlay()
    {
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        if (AppMode.IsTeacher)
        {
            FakeEntitlementOverlay.Spawn();
        }
#endif
    }
}
