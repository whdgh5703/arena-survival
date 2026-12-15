using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArenaSurvival
{
    // 장비 획득 문구. 등급이 높을수록 연출이 화려해진다.
    // 일반: 작은 흰 글씨 / 희귀: 파란 글씨 + 슬라이드 / 영웅: 보라색 큰 글씨 + 외곽 빛 + 효과음
    // 전설: 화면 중앙 금색 배너 + 확대 애니메이션 + 화면 번쩍임 + 파티클 + 흔들림
    public class PickupFeed : MonoBehaviour
    {
        [SerializeField] RectTransform feedRoot;
        [SerializeField] CanvasGroup legendaryBanner;
        [SerializeField] TMP_Text legendaryName;
        [SerializeField] Image legendaryIcon;
        [SerializeField] Image flash;
        [SerializeField] RectTransform particleRoot;
        [SerializeField] TMP_FontAsset font;
        const float LineHeight = 38f;
        readonly List<RectTransform> lines = new List<RectTransform>();
        Coroutine legendaryRoutine;

        public void ShowPickup(ItemInstance item)
        {
            string text = $"{Grades.Name(item.grade)}  {item.DisplayName}";
            switch (item.grade)
            {
                case ItemGrade.Common:
                    AddLine("+ " + item.DisplayName, Grades.Color(item.grade), 20, false, false, 1.6f);
                    SoundManager.Play(Sfx.Pickup, 0.6f);
                    break;
                case ItemGrade.Rare:
                    AddLine("+ " + text, Grades.Color(item.grade), 24, true, false, 2f);
                    SoundManager.Play(Sfx.Pickup);
                    break;
                case ItemGrade.Epic:
                    AddLine("+ " + text, Grades.Color(item.grade), 32, true, true, 2.6f);
                    SoundManager.Play(Sfx.PickupEpic);
                    CameraShake.Shake(0.1f, 0.15f);
                    break;
                default:
                    if (legendaryRoutine != null) StopCoroutine(legendaryRoutine);
                    legendaryRoutine = StartCoroutine(Legendary(item));
                    break;
            }
        }

        public void ShowMessage(string message, Color color) => AddLine(message, color, 20, false, false, 1.8f);

        public void Clear()
        {
            StopAllCoroutines();
            foreach (var line in lines) if (line) Destroy(line.gameObject);
            lines.Clear();
            foreach (Transform p in particleRoot) Destroy(p.gameObject);
            legendaryBanner.gameObject.SetActive(false);
            flash.color = Color.clear;
            legendaryRoutine = null;
        }

        void AddLine(string message, Color color, float size, bool slide, bool glow, float life)
        {
            var go = new GameObject("PickupLine", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = (RectTransform)go.transform;
            rect.SetParent(feedRoot, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(900f, LineHeight);
            var text = go.GetComponent<TextMeshProUGUI>();
            if (font) text.font = font;
            text.text = message;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.color = color;
            if (glow)
            {
                text.fontStyle = FontStyles.Bold;
                text.outlineWidth = 0.2f;
                text.outlineColor = new Color(1f, 1f, 1f, 0.8f);
            }
            // 새 줄이 맨 아래, 이전 줄은 위로 밀린다. 최대 5줄
            lines.Insert(0, rect);
            while (lines.Count > 5)
            {
                if (lines[5]) Destroy(lines[5].gameObject);
                lines.RemoveAt(5);
            }
            StartCoroutine(LineRoutine(rect, text, color, slide, glow, life));
        }

        void Update()
        {
            lines.RemoveAll(l => !l);
            for (int i = 0; i < lines.Count; i++)
            {
                var pos = lines[i].anchoredPosition;
                pos.y = Mathf.Lerp(pos.y, i * LineHeight, Time.unscaledDeltaTime * 12f);
                lines[i].anchoredPosition = pos;
            }
        }

        IEnumerator LineRoutine(RectTransform rect, TMP_Text text, Color color, bool slide, bool glow, float life)
        {
            for (float t = 0f; t < life && rect; t += Time.unscaledDeltaTime)
            {
                float p = t / life;
                var pos = rect.anchoredPosition;
                pos.x = slide ? Mathf.Lerp(-260f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.25f))) : 0f;
                rect.anchoredPosition = pos;
                if (glow)
                {
                    rect.localScale = Vector3.one * Mathf.Lerp(1.5f, 1f, Mathf.Clamp01(t / 0.3f));
                    text.outlineColor = Color.Lerp(color, Color.white, (Mathf.Sin(t * 12f) + 1f) * 0.5f);
                }
                color.a = p < 0.75f ? 1f : Mathf.InverseLerp(1f, 0.75f, p);
                text.color = color;
                yield return null;
            }
            if (rect)
            {
                lines.Remove(rect);
                Destroy(rect.gameObject);
            }
        }

        IEnumerator Legendary(ItemInstance item)
        {
            SoundManager.Play(Sfx.PickupLegendary);
            CameraShake.Shake(0.45f, 0.5f);
            legendaryName.text = item.DisplayName;
            legendaryIcon.sprite = item.data.Icon;
            legendaryIcon.enabled = item.data.Icon;
            legendaryBanner.gameObject.SetActive(true);
            SpawnParticles(36);
            var bannerRect = (RectTransform)legendaryBanner.transform;
            const float total = 2.8f;
            for (float t = 0f; t < total; t += Time.unscaledDeltaTime)
            {
                // 0 → 1.3배로 튀어나왔다가 1배로 자리 잡는다.
                float pop = t < 0.18f ? Mathf.Lerp(0f, 1.3f, t / 0.18f) : Mathf.Lerp(1.3f, 1f, Mathf.Clamp01((t - 0.18f) / 0.15f));
                bannerRect.localScale = Vector3.one * pop;
                legendaryBanner.alpha = t < total - 0.5f ? 1f : Mathf.InverseLerp(total, total - 0.5f, t);
                flash.color = new Color(1f, 0.95f, 0.75f, Mathf.Lerp(0.65f, 0f, t / 0.45f));
                yield return null;
            }
            legendaryBanner.gameObject.SetActive(false);
            flash.color = Color.clear;
            legendaryRoutine = null;
        }

        void SpawnParticles(int count)
        {
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Spark", typeof(RectTransform), typeof(Image));
                var rect = (RectTransform)go.transform;
                rect.SetParent(particleRoot, false);
                rect.sizeDelta = Vector2.one * Random.Range(8f, 18f);
                var image = go.GetComponent<Image>();
                image.raycastTarget = false;
                image.color = Color.Lerp(new Color(1f, 0.76f, 0.2f), Color.white, Random.value * 0.6f);
                Vector2 velocity = Random.insideUnitCircle.normalized * Random.Range(300f, 750f);
                StartCoroutine(Particle(rect, image, velocity, Random.Range(0.7f, 1.3f)));
            }
        }

        IEnumerator Particle(RectTransform rect, Image image, Vector2 velocity, float life)
        {
            var color = image.color;
            for (float t = 0f; t < life && rect; t += Time.unscaledDeltaTime)
            {
                rect.anchoredPosition += velocity * Time.unscaledDeltaTime;
                velocity *= 1f - 2.5f * Time.unscaledDeltaTime;
                rect.localRotation = Quaternion.Euler(0f, 0f, t * 360f);
                color.a = 1f - t / life;
                image.color = color;
                yield return null;
            }
            if (rect) Destroy(rect.gameObject);
        }
    }
}
