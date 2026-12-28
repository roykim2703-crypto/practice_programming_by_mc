using TMPro;
using UnityEngine;

public sealed class CreativeFeedback : MonoBehaviour
{
    [SerializeField] TMP_Text comboLabel, comboShadow, effectLabel, effectShadow;
    [SerializeField] TMP_Text[] bubbles;
    static readonly string[] Cheers = { "Nice!", "On fire!", "Keep it up!", "Spot on!", "Sharp!", "Perfect!" };
    int combo, cheer = -1;
    float lastHit, effectStart;
    Vector2 source;
    Color hue;
    bool previewing;
    const float Lifetime = 2.1f;

    void Awake()
    {
        comboLabel.gameObject.SetActive(false);
        comboShadow.gameObject.SetActive(false);
        HideEffect();
    }

    public void Submit(bool exact)
    {
        combo = exact ? combo + 1 : 0;
        comboLabel.gameObject.SetActive(exact);
        comboShadow.gameObject.SetActive(exact);
        if (!exact) return;

        lastHit = Time.unscaledTime;
        cheer = (cheer + Random.Range(1, Cheers.Length)) % Cheers.Length;
        comboLabel.text = comboShadow.text = $"{combo}x COMBO!\n<size=65%>{Cheers[cheer]}</size>";
        comboLabel.color = new Color32(255, 241, 38, 255);
        comboShadow.color = new Color32(55, 34, 9, 255);
    }

    public void ShowEffect(string command, Vector2 player, float scale)
    {
        previewing = false;
        string effect = command.Split(' ')[3];
        hue = effect switch
        {
            "instant_health" or "regeneration" => new Color32(255, 114, 152, 255),
            "jump_boost" => new Color32(149, 255, 105, 255),
            "strength" => new Color32(255, 142, 77, 255),
            "blindness" or "nausea" => new Color32(219, 146, 255, 255),
            "glowing" or "night_vision" => new Color32(255, 244, 112, 255),
            _ => new Color32(126, 236, 255, 255)
        };
        effectStart = Time.unscaledTime;
        source = player + Vector2.up * (scale * 96);
        effectLabel.text = effectShadow.text = effect.Replace('_', ' ').ToUpperInvariant();
        effectLabel.gameObject.SetActive(true);
        effectShadow.gameObject.SetActive(true);
        foreach (TMP_Text bubble in bubbles)
        {
            bubble.color = hue;
            bubble.gameObject.SetActive(true);
        }
    }

    public void Preview(string command, string message)
    {
        HideEffect();
        previewing = true;
        effectStart = Time.unscaledTime;
        source = new Vector2(0, command.Contains(" actionbar ") ? 20 : 93);
        hue = command switch
        {
            _ when command.Contains("gold") => new Color32(255, 176, 52, 255),
            _ when command.Contains("aqua") => Color.cyan,
            _ when command.Contains("green") => new Color32(101, 255, 100, 255),
            _ when command.Contains("red") => new Color32(255, 100, 100, 255),
            _ when command.Contains("blue") => new Color32(120, 151, 255, 255),
            _ when command.Contains("yellow") => Color.yellow,
            _ when command.Contains("gray") => Color.gray,
            _ when command.Contains("#55FFAA") => new Color32(85, 255, 170, 255),
            _ when command.StartsWith("data ") => new Color32(165, 255, 165, 255),
            _ => Color.white
        };
        if (command.Contains("bold\":true") || command.Contains("bold:true")) message = "<b>" + message + "</b>";
        if (command.Contains("italic:true")) message = "<i>" + message + "</i>";
        if (command.Contains("underlined:true")) message = "<u>" + message + "</u>";
        effectLabel.text = effectShadow.text = message;
        effectLabel.gameObject.SetActive(true);
        effectShadow.gameObject.SetActive(true);
    }

    void HideEffect()
    {
        effectLabel.gameObject.SetActive(false);
        effectShadow.gameObject.SetActive(false);
        foreach (TMP_Text bubble in bubbles) bubble.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        float now = Time.unscaledTime;
        if (combo > 0)
        {
            float age = now - lastHit;
            float pulse = .96f + .065f * Mathf.Cos(age * 7.5f) + .15f * Mathf.Exp(-9 * age);
            comboLabel.rectTransform.localScale = comboShadow.rectTransform.localScale = Vector3.one * pulse;
        }
        if (!effectLabel.gameObject.activeSelf) return;
        float t = (now - effectStart) / Lifetime;
        if (t >= 1) { HideEffect(); return; }

        float opacity = Mathf.Clamp01((1 - t) * 4);
        float top = ((RectTransform)transform).rect.height * .365f;
        Vector2 label = new Vector2(Mathf.Clamp(source.x, -167, 167),
            Mathf.Min(top, source.y + 14 + 28 * t));
        Wave(effectLabel, label, hue, t, opacity);
        Wave(effectShadow, label + new Vector2(1.5f, -1.5f), Color.black, t, opacity);
        if (previewing) return;

        for (int i = 0; i < bubbles.Length; i++)
        {
            float u = Mathf.Repeat(t * 1.7f + i * .37f, 1);
            float side = i % 2 == 0 ? -1 : 1;
            RectTransform r = bubbles[i].rectTransform;
            r.anchoredPosition = source + new Vector2(side * (27 + 10 * Mathf.Sin(8 * u + i)), 92 * u - 55);
            r.localScale = Vector3.one * (.55f + u * .65f);
            bubbles[i].alpha = opacity * Mathf.Sin(u * Mathf.PI);
        }
    }

    static void Wave(TMP_Text label, Vector2 position, Color color, float t, float opacity)
    {
        label.rectTransform.anchoredPosition = position;
        color.a = opacity;
        label.color = color;
        label.ForceMeshUpdate();
        TMP_TextInfo info = label.textInfo;
        for (int i = 0; i < info.characterCount; i++)
        {
            TMP_CharacterInfo ch = info.characterInfo[i];
            if (!ch.isVisible) continue;
            Vector3[] vertices = info.meshInfo[ch.materialReferenceIndex].vertices;
            float jump = Mathf.Clamp01(t * 9 - i * .18f);
            float y = 3 * Mathf.Sin(t * 16 - i * .8f) + 7 * Mathf.Sin(jump * Mathf.PI);
            for (int j = 0; j < 4; j++) vertices[ch.vertexIndex + j].y += y;
        }
        label.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
    }
}
