using System;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ArenaSurvival
{
    // 오브젝트 풀링: 자주 만들고 버리는 총알·적·이펙트를 비활성화해 보관했다가 다시 쓴다.
    // 실행 인자 -nopool 이면 매번 Instantiate/Destroy 하는 방식(비교 측정용)으로 동작한다.
    public class PoolManager : MonoBehaviour
    {
        internal class Pool
        {
            public string name;
            public readonly Stack<PooledObject> free = new Stack<PooledObject>();
            public int created;
            public int reused;
            public int active;
        }

        public struct PoolStat
        {
            public string name;
            public int created;
            public int reused;
            public int active;
            public int stored;
        }

        public static readonly bool Enabled = Array.IndexOf(Environment.GetCommandLineArgs(), "-nopool") < 0;
        static readonly ProfilerMarker GetMarker = new ProfilerMarker("Arena.Pool.Get");
        static readonly ProfilerMarker ReleaseMarker = new ProfilerMarker("Arena.Pool.Release");
        static PoolManager instance;
        readonly Dictionary<GameObject, Pool> pools = new Dictionary<GameObject, Pool>();

        void Awake() => instance = this;

        public static T Get<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component
        {
            using (GetMarker.Auto())
            {
                var pool = instance.PoolFor(prefab.gameObject);
                pool.active++;
                if (Enabled && pool.free.Count > 0)
                {
                    var reused = pool.free.Pop();
                    reused.inPool = false;
                    reused.transform.SetPositionAndRotation(position, rotation);
                    reused.gameObject.SetActive(true);
                    pool.reused++;
                    return reused.GetComponent<T>();
                }
                var item = Object.Instantiate(prefab, position, rotation, instance.transform);
                var marker = item.gameObject.AddComponent<PooledObject>();
                marker.pool = pool;
                pool.created++;
                return item;
            }
        }

        // 다 쓴 오브젝트를 돌려보낸다. 같은 오브젝트를 두 번 돌려보내도 한 번만 처리한다.
        public static void Release(Component component)
        {
            using (ReleaseMarker.Auto())
            {
                if (!component) return;
                var marker = component.GetComponent<PooledObject>();
                if (!marker || marker.pool == null)
                {
                    Object.Destroy(component.gameObject);
                    return;
                }
                if (marker.inPool) return;
                marker.inPool = true;
                marker.pool.active--;
                if (!Enabled)
                {
                    Object.Destroy(component.gameObject);
                    return;
                }
                component.gameObject.SetActive(false);
                marker.pool.free.Push(marker);
            }
        }

        Pool PoolFor(GameObject prefab)
        {
            if (!pools.TryGetValue(prefab, out var pool))
            {
                pool = new Pool { name = prefab.name };
                pools[prefab] = pool;
            }
            return pool;
        }

        public static List<PoolStat> Stats()
        {
            var list = new List<PoolStat>();
            if (!instance) return list;
            foreach (var pool in instance.pools.Values)
                list.Add(new PoolStat { name = pool.name, created = pool.created, reused = pool.reused, active = pool.active, stored = pool.free.Count });
            return list;
        }

        public static void ResetCounters()
        {
            if (!instance) return;
            foreach (var pool in instance.pools.Values)
            {
                pool.created = 0;
                pool.reused = 0;
            }
        }
    }
}
