using Assets.Scripts.UI;
using UnityEngine;

public class UrlOpener : MonoBehaviour
{
    private static readonly LocalizedMessage TutorialUrl = new(
        "https://voisapo.com/tutorial",
        "https://voisapo.com/tutorialen");

    public void OpenUrl(string url)
    {
        Application.OpenURL(url);
    }

    /// <summary>端末の言語に合う使い方のページを開く。「ヘルプ」ボタンの OnClick から呼ぶ。</summary>
    public void OpenTutorial()
    {
        OpenUrl(TutorialUrl.ForCurrentLanguage());
    }
}
