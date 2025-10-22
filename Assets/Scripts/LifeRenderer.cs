using UnityEngine;
using UnityEngine.Tilemaps;

public sealed class LifeRenderer : MonoBehaviour
{
    [Header("Refs")]
    public LifeGrid grid;
    public Grid gridRoot;
    public Tilemap tilemap;

    [Header("Colors")]
    public Color deadColor   = new Color(0f, 0f, 0f, 0f);
    public Color player1Base = new Color32(0x35,0x87,0xd5,0xFF);
    public Color player2Base = new Color32(0xe0,0x4d,0x85,0xFF);


    private TileBase aliveTile;
    private Texture2D whiteTex;
    private Sprite whiteSprite;
    private Tile  cachedTile;

    void Start()
    {
        if (grid == null) grid = GetComponent<LifeGrid>();
        grid.OnGridChanged += RedrawAll;

        // Create 2x2 white texture & sprite & tile at runtime
        whiteTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        whiteTex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        whiteTex.filterMode = FilterMode.Point;
        whiteTex.Apply();
        whiteSprite = Sprite.Create(whiteTex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        cachedTile = ScriptableObject.CreateInstance<Tile>();
        cachedTile.sprite = whiteSprite;
        aliveTile = cachedTile;

        var cam = Camera.main;
        if (cam != null && grid != null)
        {
            float margin = 1.8f;
            float halfH = grid.height / 2f;
            float halfW = grid.width  / 2f;
            cam.orthographicSize = Mathf.Max(halfH, halfW / cam.aspect) * margin;

            cam.transform.position = new Vector3(
                (grid.width - 1) / 2f +10,
                (grid.height - 1) / 2f - 20,
                -10f
            );
        }


        RedrawAll();
    }

    void Update()
    {
        if (grid.state == null) return;

        var bounds = tilemap.cellBounds;
        for (int x = 0; x < grid.width; ++x)
        for (int y = 0; y < grid.height; ++y)
        {
            byte s = grid.state[x, y];
            if (s == 0)
            {
                // dead => clear tile for performance, but only if it exists
                if (tilemap.HasTile(new Vector3Int(x, y, 0)))
                    tilemap.SetTile(new Vector3Int(x, y, 0), null);
                continue;
            }

            var pos = new Vector3Int(x, y, 0);
            if (!tilemap.HasTile(pos))
                tilemap.SetTile(pos, aliveTile);

            float f = grid.flash[x, y]; // -1..+1 (approx)
            var baseColor = (s == 1) ? player1Base : player2Base;

            float mult = 1f + Mathf.Clamp(f, -0.9f, 1.2f) * 0.6f;
            var final = baseColor * mult;
            final.a = 1f;

            tilemap.SetTileFlags(pos, TileFlags.None);
            tilemap.SetColor(pos, final);

            // Decay to zero to avoid permanent tint if grid didn’t step
            grid.flash[x, y] = Mathf.MoveTowards(f, 0f, Time.deltaTime * 2.5f);
        }
    }

    public void RedrawAll()
    {
        if (grid.state == null) return;
        tilemap.ClearAllTiles();

        for (int x = 0; x < grid.width; ++x)
        for (int y = 0; y < grid.height; ++y)
        {
            byte s = grid.state[x, y];
            if (s == 0) continue;

            var pos = new Vector3Int(x, y, 0);
            tilemap.SetTile(pos, aliveTile);
            var baseColor = (s == 1) ? player1Base : player2Base;
            tilemap.SetTileFlags(pos, TileFlags.None);
            tilemap.SetColor(pos, baseColor);
        }
    }

    public Vector3Int WorldToCell(Vector3 world) => tilemap.WorldToCell(world);
}

