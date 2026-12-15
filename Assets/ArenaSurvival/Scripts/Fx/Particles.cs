using UnityEngine;

namespace ArenaSurvival
{
    // 화면 전체에서 같이 쓰는 파티클 하나(픽셀 조각). 처치·피격 때 조각을 흩뿌린다.
    // 파티클 시스템을 코드로 만들어 프리팹 없이 쓴다. 조각은 Emit 으로만 내보내므로 따로 꺼낼 필요가 없다.
    public static class Particles
    {
        static ParticleSystem debris;

        static ParticleSystem Debris
        {
            get
            {
                if (debris) return debris;
                debris = Create("Debris", 600, 20);
                var main = debris.main;
                main.gravityModifier = 0f;
                var limit = debris.limitVelocityOverLifetime;
                limit.enabled = true;
                limit.dampen = 0.12f;
                limit.limit = 0f;
                var size = debris.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
                return debris;
            }
        }

        // 모든 파티클이 쓰는 공통 설정: 픽셀 사각형, 월드 좌표, 자동 재생 없음
        public static ParticleSystem Create(string name, int maxParticles, int order)
        {
            var go = new GameObject(name);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = new Material(Shader.Find("Sprites/Default"));
            renderer.sortingOrder = order;
            return system;
        }

        // 조각 count 개를 사방으로 흩뿌린다.
        public static void Burst(Vector2 position, Color color, int count, float speed, float size = 0.14f)
        {
            var system = Debris;
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                p.position = position + dir * 0.1f;
                p.velocity = dir * speed * Random.Range(0.4f, 1.2f);
                p.startColor = Color.Lerp(color, Color.white, Random.value * 0.35f);
                p.startSize = size * Random.Range(0.7f, 1.3f);
                p.startLifetime = Random.Range(0.25f, 0.55f);
                system.Emit(p, 1);
            }
        }
    }
}
