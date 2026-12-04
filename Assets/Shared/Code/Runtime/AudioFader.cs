using LoggerEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace CoreEngine
{
    /// <summary>
    /// AudioFader is a utility component that manages transitions between AudioMixerSnapshots.
    /// It maintains a history of snapshots and allows for sequential transitions with queuing.
    /// </summary>
    public class AudioFader : MonoBehaviour
    {
        [Header("Audio Mixer")]
        [SerializeField] private AudioMixer m_mixer;

        [Header("Snapshots")]
        [SerializeField] private AudioMixerSnapshot m_start;
        [SerializeField] private AudioMixerSnapshot m_next;

        [Header("Settings")]
        public float startTime = 2;
        public bool playOnStart = false;

        // History and queue to ensure consistent transitions regardless of how often Next/Prev are called
        private readonly List<AudioMixerSnapshot> m_history = new List<AudioMixerSnapshot>();
        private int m_currentIndex = -1;
        private readonly Queue<(AudioMixerSnapshot snap, float time)> m_transitionQueue = new Queue<(AudioMixerSnapshot, float)>();
        private bool m_isProcessing = false;
        private AudioMixerSnapshot m_lastEnqueuedSnapshot = null;

        // Expose current snapshot for inspectors/tools
        public AudioMixerSnapshot current
        {
            get
            {
                if (m_currentIndex >= 0 && m_currentIndex < m_history.Count)
                    return m_history[m_currentIndex];

                return null;
            }
        }

        public void Next(float time = 1f)
        {
            // use inspector-assigned `next` snapshot
            Next(m_next, time);
        }

        public void Next(AudioMixerSnapshot snapshot, float time = 1f)
        {
            if (snapshot == null) return;

            // avoid enqueuing duplicates: if snapshot is the current active or the last enqueued, skip
            if (snapshot == current) return;
            if (m_lastEnqueuedSnapshot != null && m_lastEnqueuedSnapshot == snapshot) return;

            // enqueue request and ensure processor is running
            m_transitionQueue.Enqueue((snapshot, time));
            m_lastEnqueuedSnapshot = snapshot;
            if (!m_isProcessing)
            {
                StartCoroutine(ProcessQueue());
            }
        }

        public void Prev(float time = 1f)
        {
            // determine previous snapshot from history
            AudioMixerSnapshot target = null;
            if (m_currentIndex > 0 && m_currentIndex < m_history.Count)
            {
                target = m_history[m_currentIndex - 1];
            }
            else
            {
                target = m_start;
            }

            if (target == null) return;
            // avoid enqueuing duplicates
            if (target == current) return;
            if (m_lastEnqueuedSnapshot != null && m_lastEnqueuedSnapshot == target) return;

            m_transitionQueue.Enqueue((target, time));
            m_lastEnqueuedSnapshot = target;
            if (!m_isProcessing)
            {
                StartCoroutine(ProcessQueue());
            }
        }

        // queue processing coroutine: plays transitions sequentially and updates history/indexes
        private IEnumerator ProcessQueue()
        {
            m_isProcessing = true;

            while (m_transitionQueue.Count > 0)
            {
                var (snap, time) = m_transitionQueue.Dequeue();
                if (snap == null) continue;

                snap.TransitionTo(time);
                yield return new WaitForSeconds(time);

                // update history and indices reliably
                int idx = m_history.IndexOf(snap);
                if (idx >= 0)
                {
                    // moving back to an existing snapshot in history
                    m_currentIndex = idx;
                }
                else
                {
                    // new forward snapshot: trim any forward history and append
                    if (m_currentIndex < m_history.Count - 1)
                    {
                        m_history.RemoveRange(m_currentIndex + 1, m_history.Count - (m_currentIndex + 1));
                    }
                    m_history.Add(snap);
                    m_currentIndex = m_history.Count - 1;
                }
                // if queue is now empty, clear the last-enqueued tracker so new enqueues are allowed
                if (m_transitionQueue.Count == 0)
                {
                    m_lastEnqueuedSnapshot = null;
                }
            }

            m_isProcessing = false;
        }

        #region Unity
        private void Awake()
        {
            // initialize history with the start snapshot
            if (m_start != null)
            {
                m_history.Clear();
                m_history.Add(m_start);
                m_currentIndex = 0;
            }
        }

        private IEnumerator Start()
        {
            // AudioMixer is not a component to GetComponent; rely on serialized reference if needed
            yield return new WaitForEndOfFrame();

            if (playOnStart)
            {
                Next(startTime);
            }
        }
        #endregion
    }
}