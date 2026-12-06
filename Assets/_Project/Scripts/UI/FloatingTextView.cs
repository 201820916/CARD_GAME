using TMPro;
using UnityEngine;

// 피해·실드·회복 수치가 위로 떠오르며 서서히 사라지는 플로팅 텍스트 연출 컴포넌트
public class FloatingTextView : MonoBehaviour
{
    public TMP_Text Label;
    public float FloatSpeed = 75f;
    public float Lifetime = 0.85f;

    private float elapsed = 0f;
    private RectTransform rectTransform;
    private Color baseColor = Color.white;
    private bool initialized = false;

    public void Initialize(string text, Color color, TMP_FontAsset font = null)
    {
        rectTransform = GetComponent<RectTransform>();
        if (Label == null)
        {
            Label = GetComponent<TMP_Text>();
        }

        if (Label != null)
        {
            if (font != null)
            {
                Label.font = font;
            }
            Label.text = text;
            Label.color = color;
        }

        baseColor = color;
        elapsed = 0f;
        initialized = true;
    }

    private void Update()
    {
        if (!initialized) return;

        float dt = Time.unscaledDeltaTime;
        elapsed += dt;

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition += new Vector2(0f, FloatSpeed * dt);
        }

        if (Label != null)
        {
            float alpha = Mathf.Clamp01(1f - (elapsed / Lifetime));
            Label.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
        }

        if (elapsed >= Lifetime)
        {
            Destroy(gameObject);
        }
    }
}
