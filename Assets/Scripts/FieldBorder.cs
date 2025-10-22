// FieldBorderQuad.cs
using UnityEngine;
using UnityEngine.Tilemaps;

public sealed class FieldBorderQuad : MonoBehaviour
{
    public LifeGrid grid;
    public Grid     gridRoot;
    public Tilemap  tilemap;
    public Color    color = new Color32(0x30,0x36,0x3D,0xFF);
    public float    thicknessPx = 2f; // экранные пиксели

    Sprite sprite;
    SpriteRenderer top, bot, left, right;

    void Awake()
    {
        var tex = new Texture2D(2,2, TextureFormat.RGBA32, false);
        tex.SetPixels(new[]{Color.white,Color.white,Color.white,Color.white});
        tex.Apply();
        sprite = Sprite.Create(tex, new Rect(0,0,2,2), new Vector2(0.5f,0.5f), 2f);

        top   = CreateSR("BorderTop");
        bot   = CreateSR("BorderBottom");
        left  = CreateSR("BorderLeft");
        right = CreateSR("BorderRight");
    }

    SpriteRenderer CreateSR(string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color  = color;
        sr.sortingOrder = (tilemap ? tilemap.GetComponent<TilemapRenderer>().sortingOrder : 0) + 5;
        return sr;
    }

    void OnEnable(){ Rebuild(); }
    void Update(){ Rebuild(); } // если меняешь zoom/размеры

    void Rebuild()
    {
        if (!grid || !gridRoot || !tilemap) return;
        var cam = Camera.main; if (!cam) return;

        var cs       = gridRoot.cellSize;
        var c00      = tilemap.GetCellCenterWorld(new Vector3Int(0,0,0));
        float x0     = c00.x - cs.x * .5f;
        float y0     = c00.y - cs.y * .5f;
        float x1     = x0 + grid.width  * cs.x;
        float y1     = y0 + grid.height * cs.y;

        // 1px в мире:
        float wpp = (cam.orthographicSize * 2f) / Screen.height;
        float t   = Mathf.Max(1f, thicknessPx) * wpp;

        // позиции центров и масштабы
        top.transform.position    = new Vector3((x0+x1)/2f, y1 + t/2f, -0.1f);
        bot.transform.position    = new Vector3((x0+x1)/2f, y0 - t/2f, -0.1f);
        left.transform.position   = new Vector3(x0 - t/2f,  (y0+y1)/2f, -0.1f);
        right.transform.position  = new Vector3(x1 + t/2f,  (y0+y1)/2f, -0.1f);

        top.transform.localScale   = new Vector3((x1-x0), t, 1f);
        bot.transform.localScale   = new Vector3((x1-x0), t, 1f);
        left.transform.localScale  = new Vector3(t, (y1-y0), 1f);
        right.transform.localScale = new Vector3(t, (y1-y0), 1f);
    }
}

