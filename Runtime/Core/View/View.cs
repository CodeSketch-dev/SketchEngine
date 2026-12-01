using System;
using UnityEngine;
using DG.Tweening;
using UnityEngine.Events;
using System.Threading;

using SketchEngine.Mono;
using Cysharp.Threading.Tasks;
using SketchEngine.Core.Async;

namespace SketchEngine.UIView
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class View : MonoCached
    {
        [Header("Config")]
        [Min(0f)]
        [SerializeField] float _openDuration = 0.1f;

        [Min(0f)]
        [SerializeField] float _closeDuration = 0.1f;

        [Header("Extra")]
        [SerializeReference, SubclassSelector] ViewExtra[] _extras = Array.Empty<ViewExtra>();

        [SerializeField] bool _hideOnBlock = false;

        [Header("Transition")]
        [SerializeField] ViewTransitionEntity[] _transitionEntities;

        [Header("Event")]
        [SerializeField] UnityEvent _onOpenStart;
        [SerializeField] UnityEvent _onOpenEnd;
        [SerializeField] UnityEvent _onCloseStart;
        [SerializeField] UnityEvent _onCloseEnd;
        [SerializeField] UnityEvent _onShowStart;
        [SerializeField] UnityEvent _onShowEnd;
        [SerializeField] UnityEvent _onHideStart;
        [SerializeField] UnityEvent _onHideEnd;

        [Header("Lifecycle")]
        [Tooltip("Nếu bật, sau khi Close xong sẽ Destroy(GameObject)")]
        [SerializeField] bool _destroyOnClose = true;

        [Tooltip("Nếu bật, sau khi Hide xong sẽ Destroy(GameObject)")]
        [SerializeField] bool _destroyOnHide = false;

        [Tooltip("Nếu KHÔNG destroy khi Close, có set inactive không? (mặc định: không)")]
        [SerializeField] bool _setInactiveOnCloseIfNotDestroy = false;

        CancelToken _cancelToken;

        Sequence _sequence;
        CanvasGroup _canvasGroup;

        public CanvasGroup CanvasGroup => _canvasGroup ?? (_canvasGroup = GetComponent<CanvasGroup>());

        public Sequence sequence => _sequence;

        public UnityEvent onOpenStart => _onOpenStart;
        public UnityEvent onOpenEnd => _onOpenEnd;
        public UnityEvent onCloseStart => _onCloseStart;
        public UnityEvent onCloseEnd => _onCloseEnd;
        public UnityEvent onShowStart => _onShowStart;
        public UnityEvent onShowEnd => _onShowEnd;
        public UnityEvent onHideStart => _onHideStart;
        public UnityEvent onHideEnd => _onHideEnd;

        public bool interactable { get => CanvasGroup.interactable; set => CanvasGroup.interactable = value; }
        public bool hideOnBlock => _hideOnBlock;

        /// <summary>True nếu View sẽ bị Destroy() ngay sau khi Close xong (không reopen được nữa).</summary>
        public bool DestroyOnClose => _destroyOnClose;

        #region MonoBehaviour
        void Awake()
        {
            _canvasGroup = CanvasGroup;
        }

        void OnDestroy()
        {
            // Cancel token
            _cancelToken?.Cancel();

            // Kill tweens
            _sequence?.Kill();
        }
        #endregion

        #region Private
        [ContextMenu("GetTransitionEntities")]
        void GetTransitionEntities()
        {
            _transitionEntities = GetComponentsInChildren<ViewTransitionEntity>(true);
        }

        void ConstructSequence()
        {
            if (_sequence != null)
                return;

            _sequence?.Kill();
            _sequence = DOTween.Sequence();

            if ((_extras == null || _extras.Length == 0) && (_transitionEntities == null || _transitionEntities.Length == 0))
            {
                _sequence.AppendInterval(1.0f);
            }
            else
            {
                if (_extras != null)
                {
                    for (int i = 0; i < _extras.Length; i++)
                        _extras[i]?.Apply(this);
                }

                if (_transitionEntities != null)
                {
                    for (int i = 0; i < _transitionEntities.Length; i++)
                        _transitionEntities[i]?.Apply(this);
                }
            }

            _sequence.SetUpdate(true);
            _sequence.SetAutoKill(false);
        }

        async UniTask ProcessOpen(bool isShow)
        {
            // Handle cancel token
            _cancelToken?.Cancel();
            _cancelToken = new CancelToken();

            ConstructSequence();

            // Open start callback
            if (isShow) _onShowStart?.Invoke();
            else _onOpenStart?.Invoke();

            // Active object when open (in case it hidden before)
            GameObjectCached.SetActive(true);

            CanvasGroup.interactable = false;

            if (_openDuration > 0.0f)
            {
                _sequence.timeScale = _openDuration > 0.0f ? 1.0f / _openDuration : 1.0f;

                _sequence.Complete();
                _sequence.Restart();
                _sequence.Play();

                await UniTask.WaitForSeconds(_openDuration, true, cancellationToken: _cancelToken.Token);
            }
            else
            {
                _sequence.Complete();
            }

            // Object có thể đã bị Destroy() từ bên ngoài (không qua Close()/Hide()) trong lúc await -
            // thiếu check này thì CanvasGroup.interactable bên dưới có thể ném MissingReferenceException.
            if (this == null) return;

            // Open end callback
            if (isShow) _onShowEnd?.Invoke();
            else _onOpenEnd?.Invoke();

            if (_canvasGroup)
                CanvasGroup.interactable = true;
        }

        async UniTask ProcessClose(bool isHiding)
        {
            // Handle cancel token
            _cancelToken?.Cancel();
            _cancelToken = new CancelToken();

            ConstructSequence();

            // Close start callback
            if (isHiding) _onHideStart?.Invoke();
            else _onCloseStart?.Invoke();

            if (_canvasGroup)
                CanvasGroup.interactable = false;

            if (_closeDuration > 0.0f)
            {
                _sequence.timeScale = _closeDuration > 0.0f ? 1.0f / _closeDuration : 1.0f;

                _sequence.Complete();
                _sequence.PlayBackwards();

                await UniTask.WaitForSeconds(_closeDuration, true, cancellationToken: _cancelToken.Token);
            }
            else
            {
                _sequence.Rewind();
            }

            if (this == null) return;

            if (isHiding)
            {
                _onHideEnd?.Invoke();

                if (_destroyOnHide)
                {
                    // Huỷ hẳn object sau khi hide
                    Destroy(gameObject);
                    return;
                }
                else
                {
                    GameObjectCached.SetActive(false);
                }
            }
            else
            {
                _onCloseEnd?.Invoke();

                if (_destroyOnClose)
                {
                    // Huỷ hẳn object sau khi close
                    Destroy(gameObject);
                    return;
                }
                else if (_setInactiveOnCloseIfNotDestroy)
                {
                    // Tuỳ chọn: nếu không destroy khi close thì tắt GameObject
                    GameObjectCached.SetActive(false);
                }
            }
        }
        #endregion

        #region Public API
        public void Open()
        {
            ProcessOpen(false).Forget();
        }

        public void Close()
        {
            ProcessClose(false).Forget();
        }

        public void Reveal()
        {
            if (_canvasGroup)
                CanvasGroup.interactable = true;
            if (_hideOnBlock)
                ProcessOpen(true).Forget();
        }

        public void Block()
        {
            if (_canvasGroup)
                CanvasGroup.interactable = false;
            if (_hideOnBlock)
                ProcessClose(true).Forget();
        }
        #endregion
    }
}
