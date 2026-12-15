using UnityEngine;

namespace ArenaSurvival
{
    // 풀에서 꺼낸 오브젝트에 붙는 표식. 어느 풀로 돌아갈지 기억한다.
    public class PooledObject : MonoBehaviour
    {
        internal PoolManager.Pool pool;
        internal bool inPool;
    }
}
