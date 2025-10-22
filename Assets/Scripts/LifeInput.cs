using UnityEngine;
using UnityEngine.InputSystem;

public sealed class LifeInput : MonoBehaviour
{
    public Camera cam;
    public LifeGrid grid;
    public LifeRenderer rendererRef;
    public LifeUI ui;

    [Header("Brush")]
    public string currentPattern = "None";
    public int    brushOwner = 0; // 0 auto/classic, 1 p1, 2 p2

    void Start()
    {
        if (cam == null) cam = Camera.main;
    }

    void Update()
    {
        if (grid == null || rendererRef == null) return;

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            var w = cam.ScreenToWorldPoint((Vector3)Mouse.current.position.ReadValue());
            var c = rendererRef.WorldToCell(w);

            if (c.x < 0 || c.y < 0 || c.x >= grid.width || c.y >= grid.height) return;

            var pattern = Patterns.Presets.ContainsKey(currentPattern) ? Patterns.Presets[currentPattern] : Patterns.Presets["None"];
            if (pattern.Length == 0)
            {
                grid.ToggleCell(c.x, c.y, brushOwner);
            }
            else
            {
                foreach (var p in pattern)
                {
                    int x = c.x + p.x;
                    int y = c.y + p.y;
                    if ((uint)x < (uint)grid.width && (uint)y < (uint)grid.height)
                    {
                        if (grid.mode == LifeMode.Classic)
                            grid.state[x, y] = 1;
                        else
                            grid.state[x, y] = (byte)((brushOwner == 0) ? grid.currentPlayer : brushOwner);
                    }
                }
                grid.OnGridChanged?.Invoke();
            }
        }
    }

    public void SetPattern(string name)
    {
        currentPattern = name;
    }

    public void SetBrushOwner(int owner)
    {
        brushOwner = owner; // 0/1/2
    }
}

