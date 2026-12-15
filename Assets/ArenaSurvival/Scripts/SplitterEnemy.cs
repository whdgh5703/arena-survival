using UnityEngine;

namespace ArenaSurvival
{
    // 분열체: 추적형처럼 다가오고, 처치되면 작은 파편 여러 마리로 갈라진다. (갈라지는 처리는 WaveManager)
    public class SplitterEnemy : EnemyBase
    {
        [SerializeField] EnemyBase childPrefab;
        [SerializeField] int childCount = 2;

        public EnemyBase ChildPrefab => childPrefab;
        public int ChildCount => childCount;

        protected override void Move()
        {
            Vector2 direction = ((Vector2)target.position - body.position).normalized;
            body.linearVelocity = Steer(direction) * Speed;
        }
    }
}
