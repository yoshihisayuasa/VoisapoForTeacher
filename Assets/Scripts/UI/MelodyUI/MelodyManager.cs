using Assets.Scripts.Infrastructure;
using Assets.Scripts.Domain.Entities;
using Assets.Scripts.Domain.StaticValues;
using Assets.Scripts.Domain.ValueObjects;
using R3;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets.Scripts.UI.MelodyUI
{
    public sealed class MelodyManager : MonoBehaviour
    {
        public static MelodyManager Instance { get; private set; }
        public Melody CurrentMelody { get; private set; }

        private readonly Subject<Melody> _melodyChanged = new();
        public Observable<Melody> MelodyChanged => _melodyChanged;

        private readonly Subject<Unit> _leavingForMelodyCreate = new();
        /// <summary>演奏画面を離れてメロディ作成画面へ移るとき。相手の演奏を止めるために使う。</summary>
        public Observable<Unit> LeavingForMelodyCreate => _leavingForMelodyCreate;

        private const string _jsonFileName = "savedata3";
        private const string _legacyJsonFileName = "savedata2";

        private readonly List<SavedMelody> _melodies = new();

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                PersistentRegistry.Register(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// 保存したメロディを読み込むのは先生だけ。生徒はメロディを保存せず、弾くメロディは先生から届く。
        /// </summary>
        private void Start()
        {
            if (!AppMode.IsTeacher)
            {
                return;
            }

            var loadedEntries = MelodyJsonLoader.LoadFromJsonResource(_jsonFileName, _legacyJsonFileName);
            if (loadedEntries.Count > 0)
            {
                _melodies.AddRange(loadedEntries);
                CurrentMelody = FindDefaultMelody();
            }
        }

        private Melody FindDefaultMelody()
        {
            return _melodies[0].Melody;
        }

        public IReadOnlyList<SavedMelody> GetAllMelodies() => _melodies;
        public bool ContainsMelodyWithName(string name) => _melodies.Exists(e => e.Melody.Name == name);

        /// <summary>
        /// メロディを読み込めていれば onLoaded、読み込めていなければ onFailed を呼ぶ。
        /// 削除できない組み込みメロディがあるため、読み込めていれば一覧が空になることはない。
        /// </summary>
        public void GateLoaded(Action onLoaded, Action onFailed)
        {
            if (_melodies.Count > 0)
            {
                onLoaded();
                return;
            }
            onFailed();
        }

        /// <summary>
        /// メロディをもう1つ増やせるなら onAllowed、一覧がいっぱいなら onFull を呼ぶ。
        /// </summary>
        public void GateAdd(Action onAllowed, Action onFull)
        {
            if (_melodies.Count < MelodyListRules.MaxMelodies)
            {
                onAllowed();
                return;
            }
            onFull();
        }

        /// <summary>
        /// メロディを一覧に加えて保存し、onAdded を呼ぶ。保存できなければ一覧に加えず、onFailed を呼ぶ。
        /// </summary>
        public void AddMelody(Melody melody, Action onAdded, Action onFailed)
        {
            var entry = new SavedMelody(melody, NextAvailablePosition());
            _melodies.Add(entry);
            if (MelodyJsonLoader.TrySaveAllMelodies(_jsonFileName, _melodies))
            {
                onAdded();
                return;
            }

            // 一覧に残すと、もう一度保存しようとしたときに同名のメロディとして弾かれる。
            _melodies.Remove(entry);
            onFailed();
        }

        /// <summary>
        /// 未使用のポジション（スロット番号）のうち最小のものを返す。
        /// 途中のメロディを削除して歯抜けができても、その空きを優先的に埋める。
        /// </summary>
        private int NextAvailablePosition()
        {
            int position = 0;
            while (_melodies.Exists(e => e.Position == position))
            {
                position++;
            }
            return position;
        }

        public void SetCurrentMelody(Melody melody)
        {
            CurrentMelody = melody;
            _melodyChanged.OnNext(melody);
        }

        public void ResetToDefault()
        {
            SetCurrentMelody(FindDefaultMelody());
        }

        /// <summary>
        /// メロディを一覧から取り除いて保存する。保存できなければ onSaveFailed を呼ぶ。
        /// </summary>
        public void RemoveMelody(SavedMelody entry, Action onSaveFailed)
        {
            _melodies.Remove(entry);
            MoveOverflowIntoFreeSlot();
            if (CurrentMelody == entry.Melody)
            {
                ResetToDefault();
            }
            SaveAllMelodies(onSaveFailed);
        }

        /// <summary>
        /// 旧バージョンから上限を超えて引き継いだメロディは、枠がなく一覧に出ていない。
        /// 削除で空いた枠へ1つ移し、一覧に出す。
        /// </summary>
        private void MoveOverflowIntoFreeSlot()
        {
            var overflow = _melodies.Find(e => e.Position >= MelodyListRules.MaxMelodies);
            overflow?.SetPosition(NextAvailablePosition());
        }

        /// <summary>
        /// 今の一覧を保存する。保存できなければ onFailed を呼ぶ。
        /// 失敗しても一覧は変更したままにする。次に保存できたときに、まとめて書き出される。
        /// </summary>
        public void SaveAllMelodies(Action onFailed)
        {
            if (!MelodyJsonLoader.TrySaveAllMelodies(_jsonFileName, _melodies))
            {
                onFailed();
            }
        }

        public void NavigateToMelodyCreate()
        {
            // 鳴らしていたメロディも手放す。覚えたままだと、それが Single のとき、作成画面で鍵盤を離すたびに
            // 演奏の終わりとして扱われ、入力の確認音がすぐ切れる。
            MelodyPlayer.Instance.StopByOperation();
            _leavingForMelodyCreate.OnNext(Unit.Default);
            CurrentMelody = null;
            AutoKeyChangeManager.Instance.SetState(AutoKeyChangeState.None);
            EarphoneModeManager.Instance.SetMode(false);
            SceneManager.LoadScene(SceneNames.MelodyCreate);
        }

        private void OnDestroy()
        {
            _melodyChanged.Dispose();
            _leavingForMelodyCreate.Dispose();
        }
    }
}
