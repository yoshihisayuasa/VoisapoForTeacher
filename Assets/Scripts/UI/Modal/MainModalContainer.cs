using UnityScreenNavigator.Runtime.Core.Modal;

namespace Assets.Scripts.UI.Modal
{
    /// <summary>
    /// 各シーンに1つ置いてある、モーダルを出す場所。
    /// </summary>
    public static class MainModalContainer
    {
        public static ModalContainer Current => ModalContainer.Find("ModalContainer");
    }
}
