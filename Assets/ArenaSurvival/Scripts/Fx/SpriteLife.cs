using UnityEngine;

namespace ArenaSurvival
{
    // 가만히 있는 픽셀 그림에 생기를 준다.
    // 움직이면 통통 튀고, 서 있으면 숨 쉬듯 살짝 늘었다 줄고, 맞으면 납작하게 찌그러졌다 돌아온다.
    // 진행 방향(또는 조준 방향)으로 그림을 좌우로 뒤집는다.
    public class SpriteLife : MonoBehaviour
    {
        [SerializeField] float hopSpeed = 14f;
        [SerializeField] float hopAmount = 0.07f;
        [SerializeField] float breathAmount = 0.025f;
        [SerializeField] bool flipByMovement = true;

        SpriteRenderer sprite;
        Vector3 baseScale;
        Vector3 lastPosition;
        float phase;
        float squash;

        void Awake()
        {
            sprite = GetComponent<SpriteRenderer>();
            baseScale = transform.localScale;
            phase = Random.value * 10f;
        }

        void OnEnable()
        {
            lastPosition = transform.position;
            squash = 0f;
            transform.localScale = baseScale;
        }

        void OnDisable() => transform.localScale = baseScale;

        // 맞았을 때 한 번 찌그러뜨린다.
        public void Hit() => squash = 1f;

        // 플레이어처럼 조준 방향으로 돌아봐야 할 때
        public void Face(float x)
        {
            if (Mathf.Abs(x) > 0.05f) sprite.flipX = x < 0f;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;   // 일시정지 중에는 그대로
            Vector3 delta = transform.position - lastPosition;
            lastPosition = transform.position;
            float speed = delta.magnitude / dt;
            if (flipByMovement && Mathf.Abs(delta.x) > 0.002f) sprite.flipX = delta.x < 0f;

            float moving = Mathf.Clamp01(speed / 2f);
            phase += dt * Mathf.Lerp(3f, hopSpeed, moving);
            float wave = Mathf.Sin(phase);
            float stretch = Mathf.Lerp(breathAmount, hopAmount, moving) * wave;
            squash = Mathf.MoveTowards(squash, 0f, dt * 7f);
            float hit = squash * 0.22f;
            transform.localScale = new Vector3(baseScale.x * (1f - stretch * 0.6f + hit), baseScale.y * (1f + stretch - hit), baseScale.z);
        }
    }
}
