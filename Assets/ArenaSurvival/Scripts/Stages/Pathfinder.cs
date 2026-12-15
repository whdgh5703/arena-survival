using System.Collections.Generic;
using UnityEngine;

namespace ArenaSurvival
{
    // 몬스터 길찾기 (흐름장, flow field)
    // 아레나를 0.5칸 격자로 나누고, 플레이어가 있는 칸에서부터 모든 칸까지의 최단 거리를 한 번에 계산한다.
    // 몬스터는 자기 칸 주변에서 거리가 가장 작은 칸 쪽으로 움직이기만 하면 장애물을 돌아 플레이어에게 온다.
    // 거리표는 플레이어가 다른 칸으로 옮기면 바로, 같은 칸에 있어도 0.5초마다 다시 계산한다.
    // 한 번 계산한 표를 모든 몬스터가 같이 쓰므로 몬스터 수가 많아도 가볍다. (뱀파이어 서바이버류에서 흔히 쓰는 방식)
    public static class Pathfinder
    {
        const float Cell = 0.5f;
        const float Clearance = 0.55f;        // 몬스터 몸 반지름 정도: 이보다 좁은 틈은 막힌 것으로 본다
        const int Straight = 10, Diagonal = 14;
        static readonly Vector2 Half = new Vector2(12f, 6.5f);
        static readonly int W = Mathf.CeilToInt(Half.x * 2f / Cell), H = Mathf.CeilToInt(Half.y * 2f / Cell);
        static readonly bool[] blocked = new bool[W * H];
        static readonly int[] cost = new int[W * H];
        static readonly Collider2D[] overlap = new Collider2D[8];
        static readonly RaycastHit2D[] hits = new RaycastHit2D[8];
        static ContactFilter2D solid = new ContactFilter2D { useTriggers = false };
        static bool dirty = true;
        static int goalCell = -1;
        static float nextRebuild;
        public static int Rebuilds { get; private set; }

        // 맵(장애물)이 바뀌면 막힌 칸을 다시 계산한다.
        public static void MarkDirty() => dirty = true;

        // from 에서 target 으로 가는 방향. 가는 길이 트여 있으면 곧장, 막혀 있으면 길을 따라 돈다.
        // preferred: 지난번에 가던 방향. 거의 같은 길이의 길이 두 갈래(장애물 왼쪽/오른쪽)일 때
        // 플레이어가 조금 움직일 때마다 갈래가 바뀌어 왔다 갔다 하지 않도록, 가던 쪽이 크게 손해가 아니면 그쪽을 유지한다.
        const int KeepMargin = 24;

        public static Vector2 Direction(Vector2 from, Vector2 target, float radius, Vector2 preferred = default)
        {
            Vector2 straight = target - from;
            float distance = straight.magnitude;
            if (distance < 0.01f) return Vector2.zero;
            straight /= distance;
            if (ClearLine(from, straight, distance, radius)) return straight;

            if (dirty) BuildBlocked();
            int goal = Index(target);
            if (goal >= 0 && (goal != goalCell || Time.time >= nextRebuild))
            {
                goalCell = goal;
                nextRebuild = Time.time + 0.5f;
                BuildCosts(goal);
            }
            int here = Index(from);
            if (here < 0 || goalCell < 0) return straight;

            // 주변 8칸 중 목표까지 거리가 가장 짧은 칸으로 (대각선은 양옆이 트여 있을 때만: 모서리를 깎지 않게)
            int hx = here % W, hy = here / W;
            int limit = blocked[here] ? int.MaxValue : cost[here];
            int best = int.MaxValue;
            Vector2 bestDirection = Vector2.zero;
            // 1단계: 가장 가까워지는 칸
            for (int k = 0; k < 8; k++)
            {
                int n = Neighbor(hx, hy, k);
                if (n >= 0 && cost[n] < limit && cost[n] < best)
                {
                    best = cost[n];
                    bestDirection = (Center(n) - from).normalized;
                }
            }
            if (bestDirection == Vector2.zero) return straight;
            // 2단계: 가던 방향과 비슷하고, 여전히 목표에 가까워지며, 최선보다 많이 멀지 않은 칸이 있으면 그쪽
            if (preferred.sqrMagnitude > 0.01f)
            {
                float bestAlign = Vector2.Dot(bestDirection, preferred);
                for (int k = 0; k < 8; k++)
                {
                    int n = Neighbor(hx, hy, k);
                    if (n < 0 || cost[n] >= limit || cost[n] > best + KeepMargin) continue;
                    Vector2 d = (Center(n) - from).normalized;
                    float align = Vector2.Dot(d, preferred);
                    if (align > bestAlign + 0.05f)
                    {
                        bestAlign = align;
                        bestDirection = d;
                    }
                }
            }
            return bestDirection;
        }

        static readonly int[] OffX = { 1, -1, 0, 0, 1, 1, -1, -1 };
        static readonly int[] OffY = { 0, 0, 1, -1, 1, -1, 1, -1 };

        // 이웃 칸 번호 (막혔거나, 대각선인데 양옆이 막혀 모서리를 깎아야 하면 -1)
        static int Neighbor(int hx, int hy, int k)
        {
            int dx = OffX[k], dy = OffY[k];
            int nx = hx + dx, ny = hy + dy;
            if (nx < 0 || ny < 0 || nx >= W || ny >= H) return -1;
            int n = ny * W + nx;
            if (blocked[n]) return -1;
            if (dx != 0 && dy != 0 && (blocked[hy * W + nx] || blocked[ny * W + hx])) return -1;
            return n;
        }

        // 장애물에 파묻혀 있을 때 가장 가까운 트인 칸의 중심 (없으면 그대로)
        public static Vector2 NearestOpen(Vector2 from)
        {
            if (dirty) BuildBlocked();
            int here = Index(from);
            if (!blocked[here]) return from;
            int hx = here % W, hy = here / W;
            for (int r = 1; r < 8; r++)
            {
                float best = float.MaxValue;
                Vector2 found = from;
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Mathf.Abs(dx) != r && Mathf.Abs(dy) != r) continue;
                        int nx = hx + dx, ny = hy + dy;
                        if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
                        int n = ny * W + nx;
                        if (blocked[n]) continue;
                        float d = (Center(n) - from).sqrMagnitude;
                        if (d < best) { best = d; found = Center(n); }
                    }
                if (best < float.MaxValue) return found;
            }
            return from;
        }

        // from 에서 to 까지 총알(반지름 radius)이 장애물에 막히지 않고 날아가는지
        public static bool ClearShot(Vector2 from, Vector2 to, float radius)
        {
            Vector2 d = to - from;
            float distance = d.magnitude;
            return distance < 0.01f || ClearLine(from, d / distance, distance, radius / 1.1f);
        }

        // 몸 크기 그대로 곧장 가도 고정된 장애물에 닿지 않는지
        static bool ClearLine(Vector2 from, Vector2 direction, float distance, float radius)
        {
            int count = Physics2D.CircleCast(from, radius * 1.1f, direction, solid, hits, distance);
            for (int i = 0; i < count; i++)
                if (!hits[i].collider.attachedRigidbody) return false;
            return true;
        }

        static int Index(Vector2 p)
        {
            int x = Mathf.FloorToInt((p.x + Half.x) / Cell);
            int y = Mathf.FloorToInt((p.y + Half.y) / Cell);
            x = Mathf.Clamp(x, 0, W - 1);
            y = Mathf.Clamp(y, 0, H - 1);
            return y * W + x;
        }

        static Vector2 Center(int index) =>
            new Vector2((index % W + 0.5f) * Cell - Half.x, (index / W + 0.5f) * Cell - Half.y);

        // 고정된(리지드바디가 없는) 충돌체와 겹치는 칸 = 막힌 칸
        static void BuildBlocked()
        {
            dirty = false;
            goalCell = -1;
            Physics2D.SyncTransforms();
            for (int i = 0; i < blocked.Length; i++)
            {
                blocked[i] = false;
                int count = Physics2D.OverlapCircle(Center(i), Clearance, solid, overlap);
                for (int k = 0; k < count; k++)
                    if (!overlap[k].attachedRigidbody) { blocked[i] = true; break; }
            }
        }

        // 다익스트라: 목표 칸에서 퍼져 나가며 각 칸까지의 거리(직선 10, 대각선 14)를 채운다.
        static readonly List<int> heap = new List<int>();

        static void BuildCosts(int goal)
        {
            Rebuilds++;
            for (int i = 0; i < cost.Length; i++) cost[i] = int.MaxValue;
            heap.Clear();
            cost[goal] = 0;
            Push(goal);
            while (heap.Count > 0)
            {
                int c = Pop();
                int cx = c % W, cy = c / W;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = cx + dx, ny = cy + dy;
                        if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
                        int n = ny * W + nx;
                        if (blocked[n]) continue;
                        bool diagonal = dx != 0 && dy != 0;
                        if (diagonal && (blocked[cy * W + nx] || blocked[ny * W + cx])) continue;
                        int next = cost[c] + (diagonal ? Diagonal : Straight);
                        if (next < cost[n])
                        {
                            cost[n] = next;
                            Push(n);
                        }
                    }
            }
        }

        // 작은 이진 힙 (비용이 가장 작은 칸을 먼저 꺼낸다)
        static void Push(int cell)
        {
            heap.Add(cell);
            int i = heap.Count - 1;
            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (cost[heap[parent]] <= cost[heap[i]]) break;
                (heap[parent], heap[i]) = (heap[i], heap[parent]);
                i = parent;
            }
        }

        static int Pop()
        {
            int top = heap[0];
            int last = heap[heap.Count - 1];
            heap.RemoveAt(heap.Count - 1);
            if (heap.Count == 0) return top;
            heap[0] = last;
            int i = 0;
            while (true)
            {
                int l = i * 2 + 1, r = l + 1, smallest = i;
                if (l < heap.Count && cost[heap[l]] < cost[heap[smallest]]) smallest = l;
                if (r < heap.Count && cost[heap[r]] < cost[heap[smallest]]) smallest = r;
                if (smallest == i) break;
                (heap[smallest], heap[i]) = (heap[i], heap[smallest]);
                i = smallest;
            }
            return top;
        }
    }
}
