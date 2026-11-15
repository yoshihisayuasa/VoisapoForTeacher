namespace Assets.Scripts.Domain.ValueObjects
{
    /// <summary>
    /// 鍵盤の音。PianoNote は次の並びを前提にしているので、守ること。
    /// ・値 0 が C で、そこから半音ずつ切れ目なく並ぶ（黒鍵判定やインターバル計算が依存）
    /// ・名前は「音名1文字＋オクターブ1桁（＋Sharp）」（画面表示と音源ファイル名が依存）
    /// ・番号はシーンやアセットに int で保存されている。先頭への追加や途中への挿入は
    ///   保存済みの番号をずらして鍵盤・音源の対応を壊すので、追加は末尾に限る
    /// </summary>
    public enum PianoNoteEnum
    {
        C2,
        C2Sharp,
        D2,
        D2Sharp,
        E2,
        F2,
        F2Sharp,
        G2,
        G2Sharp,
        A2,
        A2Sharp,
        B2,
        C3,
        C3Sharp,
        D3,
        D3Sharp,
        E3,
        F3,
        F3Sharp,
        G3,
        G3Sharp,
        A3,
        A3Sharp,
        B3,
        C4,
        C4Sharp,
        D4,
        D4Sharp,
        E4,
        F4,
        F4Sharp,
        G4,
        G4Sharp,
        A4,
        A4Sharp,
        B4,
        C5,
        C5Sharp,
        D5,
        D5Sharp,
        E5,
        F5,
        F5Sharp,
        G5,
        G5Sharp,
        A5,
        A5Sharp,
        B5,
        C6,
        C6Sharp,
        D6,
        D6Sharp,
        E6,
        F6,
        F6Sharp,
        G6,
        G6Sharp,
        A6,
        A6Sharp,
        B6
    }
}
