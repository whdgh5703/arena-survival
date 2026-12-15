using System.Collections.Generic;
using System.Text;
using TMPro;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ArenaSurvival
{
    // F3: 성능 표시. 프레임 시간(평균·최대), GC Alloc, Batches/Draw Calls, 풀 생성·재사용 수를 보여준다.
    // 강의 내용대로 평균 FPS보다 "느린 프레임(최대 ms)"을 함께 본다.
    public class PerfOverlay : MonoBehaviour
    {
        [SerializeField] TMP_Text text;
        [SerializeField] GameObject panel;
        ProfilerRecorder gcAlloc;
        ProfilerRecorder batches;
        ProfilerRecorder drawCalls;
        readonly Queue<float> frames = new Queue<float>();
        readonly StringBuilder builder = new StringBuilder(512);
        float nextRefresh;

        void OnEnable()
        {
            gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            panel.SetActive(Settings.PerfOverlay);
        }

        void OnDisable()
        {
            gcAlloc.Dispose();
            batches.Dispose();
            drawCalls.Dispose();
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f3Key.wasPressedThisFrame) Settings.PerfOverlay = !Settings.PerfOverlay;
            if (panel.activeSelf != Settings.PerfOverlay) panel.SetActive(Settings.PerfOverlay);

            frames.Enqueue(Time.unscaledDeltaTime * 1000f);
            while (frames.Count > 120) frames.Dequeue();
            if (!panel.activeSelf || Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 0.25f;

            float sum = 0f, max = 0f;
            foreach (var f in frames) { sum += f; max = Mathf.Max(max, f); }
            float avg = sum / Mathf.Max(1, frames.Count);
            builder.Clear();
            builder.Append($"FPS {1000f / avg:0}   avg {avg:0.0} ms   max {max:0.0} ms\n");
            builder.Append($"GC Alloc {Read(gcAlloc, 1f / 1024f, "KB")}   Batches {Read(batches, 1f, "")}   Draw Calls {Read(drawCalls, 1f, "")}\n");
            builder.Append(PoolManager.Enabled ? "Pooling ON\n" : "Pooling OFF (-nopool)\n");
            foreach (var stat in PoolManager.Stats())
                builder.Append($"{stat.name}: active {stat.active}  created {stat.created}  reused {stat.reused}\n");
            text.text = builder.ToString();
        }

        // 릴리스 빌드에서 지원되지 않는 카운터는 0이 아니라 n/a로 표시한다.
        static string Read(ProfilerRecorder recorder, float scale, string unit) =>
            recorder.Valid ? $"{recorder.LastValue * scale:0.#}{unit}" : "n/a";
    }
}
