using System;
using System.Collections.Generic;
using UnityEngine;

namespace BastionCore.Core
{
    /// <summary>
    /// Data Structure Implementation: Dictionary&lt;string, Queue&lt;GameObject&gt;&gt;
    /// Generic Object Pool that recycles enemies, projectiles, and visual effects
    /// in O(1) time to prevent Garbage Collection stutter in WebGL builds.
    /// </summary>
    public class ObjectPoolManager : MonoBehaviour
    {
        private readonly Dictionary<string, Queue<GameObject>> pools = new Dictionary<string, Queue<GameObject>>();
        private readonly Dictionary<string, Func<GameObject>> factories = new Dictionary<string, Func<GameObject>>();
        private readonly Dictionary<string, int> activeCounts = new Dictionary<string, int>();

        private Transform poolRoot;

        private void Awake()
        {
            poolRoot = new GameObject("PooledObjects").transform;
            poolRoot.SetParent(transform, false);
        }

        /// <summary>
        /// Registers a factory method for a pool key and pre-warms instances into its Queue.
        /// </summary>
        public void RegisterPool(string key, Func<GameObject> factory, int prewarmCount = 0)
        {
            if (!pools.ContainsKey(key))
            {
                pools[key] = new Queue<GameObject>();
                activeCounts[key] = 0;
            }

            factories[key] = factory;

            for (int i = 0; i < prewarmCount; i++)
            {
                GameObject instance = factory();
                instance.SetActive(false);
                instance.transform.SetParent(poolRoot, false);
                pools[key].Enqueue(instance);
            }
        }

        public bool HasPool(string key) => pools.ContainsKey(key);

        /// <summary>
        /// Dequeues an inactive instance in O(1), or creates one if the Queue is empty.
        /// </summary>
        public GameObject Spawn(string key, Vector3 position, Quaternion rotation)
        {
            if (!pools.TryGetValue(key, out Queue<GameObject> queue))
            {
                throw new InvalidOperationException($"Pool '{key}' is not registered.");
            }

            GameObject obj = null;
            while (queue.Count > 0 && obj == null)
            {
                obj = queue.Dequeue();
            }

            if (obj == null)
            {
                obj = factories[key]();
                obj.transform.SetParent(poolRoot, false);
            }

            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);
            activeCounts[key] = activeCounts.TryGetValue(key, out int c) ? c + 1 : 1;
            return obj;
        }

        /// <summary>
        /// Returns an instance back to its pool Queue in O(1) time.
        /// </summary>
        public void Despawn(string key, GameObject instance)
        {
            if (instance == null) return;
            if (!instance.activeSelf) return;

            instance.SetActive(false);
            instance.transform.SetParent(poolRoot, false);

            if (!pools.TryGetValue(key, out Queue<GameObject> queue))
            {
                queue = new Queue<GameObject>();
                pools[key] = queue;
            }

            queue.Enqueue(instance);
            if (activeCounts.TryGetValue(key, out int c) && c > 0)
            {
                activeCounts[key] = c - 1;
            }
        }

        public int GetTotalPooledCount()
        {
            int total = 0;
            foreach (var kvp in pools)
            {
                total += kvp.Value.Count;
            }
            return total;
        }

        public int GetTotalActiveCount()
        {
            int total = 0;
            foreach (var kvp in activeCounts)
            {
                total += kvp.Value;
            }
            return total;
        }
    }
}
