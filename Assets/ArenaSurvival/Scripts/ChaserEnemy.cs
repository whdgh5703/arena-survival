using UnityEngine;

namespace ArenaSurvival
{
    // 플레이어를 향해 곧장 달려와 몸으로 부딪히는 적
    public class ChaserEnemy : EnemyBase
    {
        protected override void Move()
        {
            Vector2 direction = ((Vector2)target.position - body.position).normalized;
            body.linearVelocity = Steer(direction) * Speed;
        }
    }
}
