using DG.Tweening;
using SketchEngine.Mono;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace SketchEngine.Utilities.Animations
{
    public class AnimationSequence : MonoCached
    {
        [Serializable, Flags]
        public enum Callback
        {
            OnStart = 1 << 1,
            OnPlay = 1 << 2,
            OnUpdate = 1 << 3,
            OnStep = 1 << 4,
            OnComplete = 1 << 5,
            OnRewind = 1 << 6,
        }

        [Serializable, Flags]
        public enum ActionOnEnable
        {
            Restart = 1 << 1,
            Complete = 1 << 2,
            PlayFoward = 1 << 3,
            PlayBackwards = 1 << 4,
        }

        [Serializable, Flags]
        public enum ActionOnDisable
        {
            Kill = 1 << 1,
            Pause = 1 << 2,
        }

        [Header("Steps")]
        [SerializeReference, SubclassSelector] AnimationSequenceStep[] _steps = new AnimationSequenceStep[0];

        [Header("Settings")]
        [SerializeField] bool _isAutoKill = true;

        [SerializeField] ActionOnEnable _actionOnEnable;

        [SerializeField] ActionOnDisable _actionOnDisable;

        [Min(-1)]
        [SerializeField] int _loopCount;

        [SerializeField] LoopType _loopType;

        [SerializeField] protected UpdateType _updateType = UpdateType.Normal;

        [SerializeField] protected bool _isIndependentUpdate = false;

        [SerializeField] float _delay;

        Sequence _sequence;
        Graphic _graphic;

        public Graphic Graphic
        {
            get
            {
                if (_graphic == null)
                    _graphic = GetComponent<Graphic>();

                return _graphic;
            }
        }

        public Sequence Sequence
        {
            get
            {
                InitSequence();

                return _sequence;
            }
        }

        void OnDestroy()
        {
            _sequence?.Kill();
        }

        protected virtual void OnEnable()
        {
            InitSequence();

            if (_actionOnEnable.HasFlag(ActionOnEnable.Complete))
                _sequence?.Complete();

            if (_actionOnEnable.HasFlag(ActionOnEnable.Restart))
                _sequence?.Restart();

            if (_actionOnEnable.HasFlag(ActionOnEnable.PlayFoward))
                _sequence?.PlayForward();

            if (_actionOnEnable.HasFlag(ActionOnEnable.PlayBackwards))
                _sequence?.PlayBackwards();
        }

        protected virtual void OnDisable()
        {
            if (_actionOnDisable.HasFlag(ActionOnDisable.Pause))
                _sequence?.Pause();

            if (_actionOnDisable.HasFlag(ActionOnDisable.Kill))
                _sequence?.Kill();
        }

        public void InitSequence()
        {
            if (_sequence.IsActive())
                return;

            _sequence?.Kill();
            _sequence = DOTween.Sequence();

            for (int i = 0; i < _steps.Length; i++)
            {
                _steps[i].AddToSequence(this);
            }

            _sequence.SetAutoKill(_isAutoKill);
            _sequence.SetLoops(_loopCount, _loopType);
            _sequence.SetDelay(_delay);
            _sequence.SetUpdate(_updateType, _isIndependentUpdate);
            _sequence.Pause();
        }

        [ContextMenu("Play")]
        public void Play()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                _sequence?.Restart();

                InitSequence();

                DG.DOTweenEditor.DOTweenEditorPreview.PrepareTweenForPreview(_sequence);
                DG.DOTweenEditor.DOTweenEditorPreview.Start();

                return;
            }
#endif
            _sequence?.Play();
        }

        public void Restart()
        {
            _sequence?.Restart();
        }

        public void PlayForward()
        {
            _sequence?.PlayForward();
        }

        public void PlayBackwards()
        {
            _sequence?.PlayBackwards();
        }

        public void Pause()
        {
            _sequence?.Pause();
        }

#if UNITY_EDITOR

        [ContextMenu("PlayBackward")]
        internal void PlayBackward()
        {
            _sequence?.PlayBackwards();
        }

        [ContextMenu("PlayFoward")]
        internal void PlayFoward()
        {
            _sequence?.PlayForward();
        }

        [ContextMenu("Stop")]
        internal void Stop()
        {
            DG.DOTweenEditor.DOTweenEditorPreview.Stop(true);

            _sequence?.Kill();
            _sequence = null;
        }

        [ContextMenu("Rewind")]
        internal void Rewind()
        {
            _sequence?.Rewind();
        }

        [ContextMenu("Complete")]
        internal void Complete()
        {
            _sequence?.Complete();
        }

#endif
    }
}