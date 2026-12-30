using Assets.Scripts.Domain.ValueObjects;
using System.Collections.Generic;

namespace Assets.Scripts.UI.Piano
{
    /// <summary>
    /// 役割：鍵盤の再生・停止と「再生中／演奏済み色」の状態管理。
    /// </summary>
    public sealed class PianoKeyPlayback
    {
        private readonly IReadOnlyDictionary<PianoNote, PianoKeyUI> _keys;
        private readonly HashSet<PianoNote> _playingKeys = new();
        private readonly HashSet<PianoNote> _coloredKeys = new();

        public PianoKeyPlayback(IReadOnlyDictionary<PianoNote, PianoKeyUI> keys)
        {
            _keys = keys;
        }

        /// <summary>現在の音量設定に音源別の倍率を掛けた、鍵盤を鳴らすときの実効音量。</summary>
        private static Volume CurrentVolume =>
            VolumeManager.Instance.Volume.Scale(SoundSourceSwitcher.Instance.CurrentVolumeMultiplier);

        /// <summary>
        /// 視覚は常に更新し、音再生は isPlaySound で制御する。
        /// </summary>
        public void Play(PianoNote pressedKey, bool isPlaySound)
        {
            _playingKeys.Add(pressedKey);
            var key = _keys[pressedKey];
            key.SetPlayingVisual();
            if (isPlaySound)
            {
                key.PlaySound(CurrentVolume);
            }
        }

        /// <summary>
        /// 指定鍵盤の音だけを鳴らす（視覚変化なし）。生徒が鍵盤を押している間の単音演奏用。
        /// </summary>
        public void PlayKeySound(PianoNote note)
        {
            _keys[note].PlaySound(CurrentVolume);
        }

        /// <summary>
        /// 指定鍵盤の音だけをフェードアウト停止する（視覚変化なし）。生徒が鍵盤を離したとき用。
        /// </summary>
        public void StopKeySound(PianoNote note)
        {
            _keys[note].StopSound(BPMManager.Instance.KeyFadeOutSeconds);
        }

        /// <summary>
        /// 鍵盤を停止し、視覚をデフォルト色に戻す。
        /// </summary>
        public void Stop(PianoNote key)
        {
            _playingKeys.Remove(key);
            _coloredKeys.Remove(key);
            StopKeySound(key);
            _keys[key].SetKeyVisual(false);
        }

        /// <summary>
        /// 鍵盤を停止し、「演奏済み」色を付けて残す。
        /// </summary>
        public void StopAndMarkPlayed(PianoNote key)
        {
            _playingKeys.Remove(key);
            StopKeySound(key);
            MarkPlayed(key);
        }

        /// <summary>
        /// 音は鳴らさず、「演奏済み」色だけを付ける。
        /// </summary>
        public void MarkPlayed(PianoNote key)
        {
            _coloredKeys.Add(key);
            _keys[key].SetKeyVisual(true);
        }

        /// <summary>
        /// 再生中の全鍵盤を停止する。
        /// setKeyVisual が true なら「演奏済み」色も含めて全色をリセットし、
        /// false なら再生中だった鍵盤を「演奏済み」色に変えて残す。
        /// </summary>
        public void StopAllKeys(bool setKeyVisual)
        {
            foreach (var key in _playingKeys)
            {
                StopKeySound(key);
                if (setKeyVisual)
                {
                    _keys[key].SetKeyVisual(false);
                }
                else
                {
                    MarkPlayed(key);
                }
            }
            _playingKeys.Clear();

            if (setKeyVisual)
            {
                foreach (var key in _coloredKeys)
                {
                    _keys[key].SetKeyVisual(false);
                }
                _coloredKeys.Clear();
            }
        }
    }
}
