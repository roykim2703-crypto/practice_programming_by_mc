using UnityEngine;

// 4px 팔 스킨의 정사각형 및 구형 2:1 배치를 지원한다.
public sealed class CreativeZombieSkin : MonoBehaviour
{
    [SerializeField] Texture2D skin;
    [SerializeField] MinecraftSkinPartGraphic[] parts;
    const float Yaw = 38f;
    const int Pixel = 6;
    const float Size = .4f;
    ZombieFormation[] graphics;
    int columns;
    float center, spacing, zoom;
    Vector2 arrival;
    float fall;
    public int VisibleCount { get; private set; }
    public float TexelsPerPixel { get; private set; }

    void Awake()
    {
        graphics = GetComponentsInChildren<ZombieFormation>(true);
        bool legacy = skin.width == 2 * skin.height;
        TexelsPerPixel = skin.width / 64f;
        Face(0, 8, 8, 8, 8, 8);
        Face(1, 20, 20, 8, 12, 4);
        Face(2, 44, 20, 4, 12, 4);
        Face(3, legacy ? 44 : 36, legacy ? 20 : 52, 4, 12, 4, legacy);
        Face(4, 4, 20, 4, 12, 4);
        Face(5, legacy ? 4 : 20, legacy ? 20 : 52, 4, 12, 4, legacy);
        Face(6, 40, 8, 8, 8, 8);
        if (legacy)
        {
            for (int i = 7; i < parts.Length; i++) parts[i].gameObject.SetActive(false);
        }
        else
        {
            Face(7, 20, 36, 8, 12, 4);
            Face(8, 44, 36, 4, 12, 4);
            Face(9, 52, 52, 4, 12, 4);
            Face(10, 4, 36, 4, 12, 4);
            Face(11, 4, 52, 4, 12, 4);
        }
        Pose(0);
    }

    public void Arrange(int count, float playerX, float playerScale)
    {
        // 한 부위에 최대 두 면(8정점). Canvas의 메시당 65k 정점 제한을 지킨다.
        VisibleCount = Mathf.Min(count, 8100);
        float gap = 68 * playerScale + 8;
        float left = playerX <= 0 ? playerX + gap : -240;
        float right = playerX <= 0 ? 240 : playerX - gap;
        float width = right - left;
        float height = Mathf.Max(55, ((RectTransform)transform.parent).rect.height * .38f - 32);
        center = (left + right) * .5f - ((RectTransform)transform).anchoredPosition.x;
        zoom = 0;
        for (int cols = 1; cols <= VisibleCount; cols++)
        {
            int rows = (VisibleCount + cols - 1) / cols;
            float fit = Mathf.Min(1, Mathf.Min(width / (80 * cols), height / (112 * rows)));
            if (fit <= zoom) continue;
            columns = cols;
            zoom = fit;
            if (fit == 1) break;
        }
        spacing = zoom * 80;
        Animate(Vector2.zero, 0);
    }

    public void Animate(Vector2 newest, float angle)
    {
        arrival = newest;
        fall = angle;
        foreach (var part in graphics) part.Refresh();
    }

    public Vector2 Slot(int index)
    {
        int row = index / columns;
        int inRow = Mathf.Min(columns, VisibleCount - row * columns);
        return new Vector2(center + (index % columns - (inRow - 1) * .5f) * spacing + 10 * zoom,
            row * 112 * zoom);
    }

    public Matrix4x4 Placement(int index, bool shadow)
    {
        Vector2 position = Slot(index);
        if (!shadow && index == VisibleCount - 1) position += arrival * zoom;
        float sin = Mathf.Sin(fall * Mathf.Deg2Rad);
        float size = zoom / (1 + 1.4f * sin);
        var rotation = Quaternion.Euler(0, 0, -fall);
        // 쓰러질 때도 각자 자기 칸 안에서 회전한다.
        Vector3 pivot = new Vector3(-10, 38);
        Vector3 anchor = (Vector3)position + pivot * zoom - rotation * pivot * size;
        anchor.y -= 20 * sin * zoom;
        return Matrix4x4.TRS(anchor, rotation, Vector3.one * size);
    }

    void Face(int index, int x, int y, int width, int height, int depth, bool mirror = false)
    {
        var part = parts[index];
        float side = index % 6 == 0 ? 1f : index % 6 == 1 ? 1.05f : .95f;
        part.Configure(skin, new RectInt(x, y, width, height),
            new RectInt(mirror ? x - depth : x + width, y, depth, height), Pixel, mirror, side);
        part.SetYaw(Yaw);
        part.rectTransform.localScale = Vector3.one * Size;
    }

    public void Pose(float stride)
    {
        float dx = Mathf.Cos(Yaw * Mathf.Deg2Rad);
        Place(0, .1f, 28, 0);
        Place(1, 0, 18, 0);
        Place(2, -6 * dx, 22, -81 + 4 * stride);
        Place(3, 6 * dx, 22, -75 - 4 * stride);
        Place(4, -2 * dx, 12, 24 * stride);
        Place(5, 2 * dx, 12, -24 * stride);
    }

    void Place(int index, float x, float y, float angle)
    {
        Quaternion rotation = Quaternion.Euler(0, 0, angle);
        Vector3 center = new Vector3(x, y);
        if (index >= 2) center += rotation * (Vector3.down * 6);
        for (int i = index; i < parts.Length; i += 6)
        {
            RectTransform rect = parts[i].rectTransform;
            rect.anchoredPosition = center * (Pixel * Size);
            rect.localRotation = rotation;
        }
    }
}
