using System.Collections.Generic;
using SketchEngine.Mono;
using UnityEngine;

namespace SketchEngine.Patterns.Pool
{
    public class PoolPrefabItem : MonoCachedOpt
    {
        [Header("Config")]
        [SerializeField] PoolPrefabConfig _config;

        // Enabled items. PoolPrefabGlobal releases them once on active-scene change (after its Clean()).
        // A static set instead of one MonoCallback event subscription per item: `event +=` copies the whole
        // multicast invocation list, measured 8.3 KB GC per spawn/despawn with 1000 live items (HashSet: 0 B).
        static readonly HashSet<PoolPrefabItem> s_Enabled = new();
        static readonly List<PoolPrefabItem> s_Snapshot = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Enabled.Clear();
            s_Snapshot.Clear();
        }

        public PoolPrefabConfig Config
        {
            get => _config;
            set => _config = value;
        }

        protected virtual void Awake()
        {
            GetCachedInterfaces<IPoolRelease>();
            GetCachedInterfaces<IPoolReleaseAync>();
        }

        protected virtual void OnEnable()
        {
            TrySubscribe();
        }

        protected virtual void OnDisable()
        {
            TryUnsubscribe();
        }

        protected virtual void OnDestroy()
        {
            TryUnsubscribe();
            PoolPrefabGlobal.NotifyDestroyed(this);
        }

        protected virtual void Start()
        {
            TrySubscribe(); // phòng trường hợp OnEnable chưa kịp
        }

        void TrySubscribe()
        {
            if (isActiveAndEnabled) s_Enabled.Add(this); // set: Start after OnEnable never double-registers
        }

        void TryUnsubscribe()
        {
            s_Enabled.Remove(this);
        }

        // Called by PoolPrefabGlobal on active-scene change, after its Clean().
        internal static void ReleaseAllEnabled()
        {
            if (s_Enabled.Count == 0) return;
            s_Snapshot.Clear();
            s_Snapshot.AddRange(s_Enabled); // Release may disable an item (OnDisable mutates the set)
            for (int i = 0; i < s_Snapshot.Count; i++)
            {
                var item = s_Snapshot[i];
                if (item) item.ReleaseOnSceneChange();
            }
            s_Snapshot.Clear();
        }

        void ReleaseOnSceneChange()
        {
            // ====== GUARDS RẤT QUAN TRỌNG ======
            if (!this || !gameObject || _config == null || !GameObjectCached) return; // Unity fake-null on destroyed component

            // Nếu đã release vào pool rồi -> bỏ qua
            if (PoolPrefabGlobal.IsReleased(this)) return;

            // Nếu không có mapping prefab/pool -> đừng tự Destroy ở đây,
            // vì scene change sẽ xử lý; tránh double-destroy trong callback.
            if (_config.Prefab == null)
                return;

            // Trả về pool (an toàn idempotent vì Global có _releasedInstances)
            PoolPrefabGlobal.Release(_config, this);
        }
    }
}