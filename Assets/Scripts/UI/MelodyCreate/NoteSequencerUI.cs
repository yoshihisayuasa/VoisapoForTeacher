using Assets.Scripts.Domain.Entities;
using Assets.Scripts.Domain.Modules;
using Assets.Scripts.Domain.ValueObjects;
using Assets.Scripts.UI.MelodyUI;
using Assets.Scripts.UI.Piano;
using R3;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Assets.Scripts.UI.MelodyCreate
{
    /// <summary>
    /// ステップ入力シーケンサーUI。
    /// コード3ボックスとメロディボックスをシーン起動時に全て生成する。
    /// 編集状態は MelodyDraft が持ち、DraftChanged のたびに全ボックスを描き直す。
    /// </summary>
    public sealed class NoteSequencerUI : MonoBehaviour
    {
        [SerializeField] private Transform _chordContainer;
        [SerializeField] private Transform _noteContainer;
        [SerializeField] private GameObject _boxPrefab;
        [SerializeField] private Button _extendButton;
        [SerializeField] private Button _deleteButton;
        [SerializeField] private Button _clearButton;
        [SerializeField] private MelodyTemplateSelectorUI _templateSelector;

        private static int MelodyBoxCount => MelodyDraft.MaxMelodySteps;

        private readonly List<NoteBoxUI> _chordBoxes = new();
        private readonly List<NoteBoxUI> _melodyBoxes = new();

        private NotePreviewPlayer _previewPlayer;

        private void Start()
        {
            _previewPlayer = new NotePreviewPlayer(this);
            InitChordBoxes();
            InitMelodyBoxes();

            _extendButton.onClick.AddListener(() => MelodyCreateManager.Instance.Extend());
            _deleteButton.onClick.AddListener(() => MelodyCreateManager.Instance.DeleteLast());
            _clearButton.onClick.AddListener(OnClearClicked);

            PianoController.Instance.OnRootKeyPressedAsObservable
                .Subscribe(OnPianoKeyClicked)
                .AddTo(this);

            // 入力の確認音を残したままメロディのプレビューを始めると、確認音を止める予約が、
            // プレビューで鳴っている同じ鍵盤を途中で止めてしまう。
            // 再生中になるのは最初の音が鳴る前なので、プレビューの音は止めない。
            MelodyPlayer.Instance.IsPlaying
                .Where(isPlaying => isPlaying)
                .Subscribe(_ => _previewPlayer.Stop())
                .AddTo(this);

            MelodyCreateManager.Instance.DraftChanged
                .Subscribe(_ => Render())
                .AddTo(this);

            Render();
        }

        // ── 初期化 ──────────────────────────────────────────────────────

        private void InitChordBoxes()
        {
            for (int i = 0; i < Chord.Length; i++)
            {
                var box = CreateBox(_chordContainer);
                _chordBoxes.Add(box);
            }
        }

        private void InitMelodyBoxes()
        {
            for (int i = 0; i < MelodyBoxCount; i++)
            {
                var box = CreateBox(_noteContainer);
                _melodyBoxes.Add(box);
            }
        }

        // ── 入力ハンドラ ─────────────────────────────────────────────────

        private void OnPianoKeyClicked(PianoNote key)
        {
            MelodyCreateManager.Instance.AddNote(key);
            _previewPlayer.Play(key);
        }

        private void OnClearClicked()
        {
            MelodyCreateManager.Instance.ClearAll();
            _templateSelector?.ResetSelection();
        }

        // ── 描画 ─────────────────────────────────────────────────────────

        private void Render()
        {
            var manager = MelodyCreateManager.Instance;
            RenderChordBoxes(manager.ChordNotes);
            RenderMelodyBoxes(manager.ChordBeats, manager.MelodyNotes);
            RenderButtons(manager);
        }

        private void RenderChordBoxes(IReadOnlyList<DraftNote> chordNotes)
        {
            for (int i = 0; i < _chordBoxes.Count; i++)
            {
                _chordBoxes[i].SetEntry(chordNotes[i]);
            }
        }

        // メロディ欄は「コード延長分の矢印 → 各音符（延長分は矢印）→ 残りは空」の順で埋める。
        private void RenderMelodyBoxes(int chordBeats, IReadOnlyList<DraftNote> melodyNotes)
        {
            int index = 0;

            for (int b = 1; b < chordBeats && index < MelodyBoxCount; b++)
            {
                _melodyBoxes[index++].ShowArrow();
            }

            foreach (var note in melodyNotes)
            {
                if (index >= MelodyBoxCount) break;
                _melodyBoxes[index++].SetEntry(note);

                for (int b = 1; b < note.Beats && index < MelodyBoxCount; b++)
                {
                    _melodyBoxes[index++].ShowArrow();
                }
            }

            while (index < MelodyBoxCount)
            {
                _melodyBoxes[index++].SetEntry(null);
            }
        }

        private void RenderButtons(MelodyCreateManager manager)
        {
            _extendButton.interactable = manager.CanExtend;
            _deleteButton.interactable = manager.HasAnyInput;
            _clearButton.interactable = manager.HasAnyInput;
        }

        // ── ヘルパー ─────────────────────────────────────────────────────

        private NoteBoxUI CreateBox(Transform parent)
        {
            var obj = Instantiate(_boxPrefab, parent);
            var box = obj.GetComponent<NoteBoxUI>();
            box.Initialize();
            return box;
        }
    }
}
