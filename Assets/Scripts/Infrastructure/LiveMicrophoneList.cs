namespace Assets.Scripts.Infrastructure
{
    /// <summary>一覧を合わせない環境用。Windows のエディタでも一覧は古いままになり、exe（Teacher-Windows）でも同じと考えられるが、ストアで配信しないので合わせない。Mac で古いままになるかは確かめていない。</summary>
    public sealed class LiveMicrophoneList : IMicrophoneList
    {
        public bool HasMissedChange => false;

        public bool HasMissedUnplug => false;

        public bool Refresh()
        {
            return false;
        }
    }
}
