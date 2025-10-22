using System.Collections.Generic;
using UnityEngine;

public enum LifeMode
{
    Classic,
    PvP
}

public sealed class LifeGrid : MonoBehaviour
{
    [Header("Grid Size")]
    public int width  = 64;
    public int height = 36;

    [Header("Mode")]
    public LifeMode mode = LifeMode.Classic;

    [Header("Sim")]
    public bool  running      = false;
    public float stepDelaySec = 0.15f;

    [Header("PvP")]
    public bool  pvpPlacementPhase = false;
    public int   pvpTokensPerPlayer = 30;
    public int   currentPlayer = 1; // 1 or 2
    public int   p1Score = 0;
    public int   p2Score = 0;

    // state: 0=dead, 1=player1 (or "alive" in classic), 2=player2
    public byte[,] state;
    private byte[,] next;

    // >0 on birth, <0 on death; decays to 0
    public float[,] flash;

    private static readonly int[] dx = { -1, 0, 1, -1, 1, -1, 0, 1 };
    private static readonly int[] dy = { -1,-1,-1,  0, 0,  1, 1, 1 };

    public int p1TokensLeft;
    public int p2TokensLeft;

    public System.Action OnGridChanged;
    public System.Action OnScoreChanged;
    public System.Action OnPhaseChanged;
    public System.Action OnMatchEnded;

    void Awake()
    {
        Allocate();
    }

    public void Allocate()
    {
        state = new byte[width, height];
        next  = new byte[width, height];
        flash = new float[width, height];
        p1Score = 0;
        p2Score = 0;
        p1TokensLeft = pvpTokensPerPlayer;
        p2TokensLeft = pvpTokensPerPlayer;
        currentPlayer = 1;
        running = false;
        pvpPlacementPhase = false;
        OnGridChanged?.Invoke();
        OnScoreChanged?.Invoke();
        OnPhaseChanged?.Invoke();
    }

    public void ClearAll()
    {
        for (int x = 0; x < width; ++x)
        for (int y = 0; y < height; ++y)
        {
            state[x, y] = 0;
            flash[x, y] = 0f;
        }
        running = false;
        OnGridChanged?.Invoke();
    }

    public void RandomFill(float aliveDensity)
    {
        var rnd = new System.Random();
        if (mode == LifeMode.Classic || pvpPlacementPhase)
        {
            for (int x = 0; x < width; ++x)
            for (int y = 0; y < height; ++y)
            {
                state[x, y] = (rnd.NextDouble() < aliveDensity) ? (byte)1 : (byte)0;
            }
        }
        else 
        {
            for (int x = 0; x < width; ++x)
            for (int y = 0; y < height; ++y)
            {
                if (rnd.NextDouble() < aliveDensity)
                    state[x, y] = (rnd.Next(2) == 0) ? (byte)1 : (byte)2;
                else
                    state[x, y] = 0;
            }
        }
        running = false;
        OnGridChanged?.Invoke();
    }

    public void ToggleCell(int x, int y, int brushOwner /* 0 auto/classic; 1 p1; 2 p2 */)
    {
        if (!InBounds(x, y)) return;

        if (mode == LifeMode.PvP && pvpPlacementPhase)
        {
            if (state[x, y] == 0)
            {
                if (currentPlayer == 1 && p1TokensLeft > 0)
                {
                    state[x, y] = 1;
                    p1TokensLeft--;
                    SwitchPlayerIfNeeded();
                }
                else if (currentPlayer == 2 && p2TokensLeft > 0)
                {
                    state[x, y] = 2;
                    p2TokensLeft--;
                    SwitchPlayerIfNeeded();
                }
            }
            else
            {
                if (state[x, y] == 1 && currentPlayer == 1)
                {
                    state[x, y] = 0; p1TokensLeft++;
                }
                else if (state[x, y] == 2 && currentPlayer == 2)
                {
                    state[x, y] = 0; p2TokensLeft++;
                }
            }
            OnPhaseChanged?.Invoke();
        }
        else
        {
            if (state[x, y] == 0)
                state[x, y] = (mode == LifeMode.Classic) ? (byte)1 : (byte)((brushOwner == 0) ? 1 : brushOwner);
            else
                state[x, y] = 0;
        }

        OnGridChanged?.Invoke();
    }

    private void SwitchPlayerIfNeeded()
    {
        currentPlayer = (currentPlayer == 1) ? 2 : 1;
    }

    public void StartClassic()
    {
        mode = LifeMode.Classic;
        pvpPlacementPhase = false;
        running = true;
        OnPhaseChanged?.Invoke();
        StopAllCoroutines();
        StartCoroutine(SimLoop());
    }

    public void StartPvPPlacement()
    {
        mode = LifeMode.PvP;
        running = false;
        p1Score = p2Score = 0;
        p1TokensLeft = pvpTokensPerPlayer;
        p2TokensLeft = pvpTokensPerPlayer;
        currentPlayer = 1;
        pvpPlacementPhase = true;
        OnScoreChanged?.Invoke();
        OnPhaseChanged?.Invoke();
    }

    public void StartPvPRun()
    {
        if (mode != LifeMode.PvP) return;
        pvpPlacementPhase = false;
        running = true;
        OnPhaseChanged?.Invoke();
        StopAllCoroutines();
        StartCoroutine(SimLoop());
    }

    public void ToggleRun()
    {
        running = !running;
        OnPhaseChanged?.Invoke();
        StopAllCoroutines();
        if (running) StartCoroutine(SimLoop());
    }

    public void StepOnce()
    {
        if (mode == LifeMode.Classic) StepClassic();
        else StepPvP();
        OnGridChanged?.Invoke();

        if (IsAllDead())
        {
            running = false;
            OnPhaseChanged?.Invoke();
            if (mode == LifeMode.PvP)
            { OnMatchEnded?.Invoke(); }
        }
    }

    private System.Collections.IEnumerator SimLoop()
    {
        while (running)
        {
            StepOnce();
            float t = Mathf.Max(0.01f, stepDelaySec);
            yield return new WaitForSeconds(t);
        }
    }

    private void StepClassic()
    {
        for (int x = 0; x < width; ++x)
        for (int y = 0; y < height; ++y)
        {
            int alive = CountAliveNeighbors(x, y);
            bool aliveNow = state[x, y] != 0;

            byte ns = 0;
            if (aliveNow)
            {
                ns = (byte)((alive == 2 || alive == 3) ? 1 : 0);
            }
            else
            {
                ns = (byte)(alive == 3 ? 1 : 0);
            }

            next[x, y] = ns;

            if (!aliveNow && ns != 0) flash[x, y] = 0.85f;
            else if (aliveNow && ns == 0) flash[x, y] = -0.75f;
            else flash[x, y] = Mathf.MoveTowards(flash[x, y], 0f, 0.25f);
        }

        SwapStates();
    }

    private void StepPvP()
    {
        int birthsP1 = 0, birthsP2 = 0;

        for (int x = 0; x < width; ++x)
        for (int y = 0; y < height; ++y)
        {
            byte cur = state[x, y];
            int alive, p1, p2;
            CountNeighborsByPlayer(x, y, out alive, out p1, out p2);

            byte ns = 0;
            if (cur != 0)
            {
                ns = (byte)((alive == 2 || alive == 3) ? cur : 0);
            }
            else
            {
                if (alive == 3)
                {
                    if (p1 > p2) { ns = 1; birthsP1++; }
                    else         { ns = 2; birthsP2++; }
                }
            }

            next[x, y] = ns;

            if (cur == 0 && ns != 0) flash[x, y] = 0.85f;
            else if (cur != 0 && ns == 0) flash[x, y] = -0.75f;
            else flash[x, y] = Mathf.MoveTowards(flash[x, y], 0f, 0.25f);
        }

        p1Score += birthsP1; p1Score -= birthsP2;
        p2Score = -p1Score;
        OnScoreChanged?.Invoke();

        SwapStates();
    }

    private void SwapStates()
    {
        var tmp = state; state = next; next = tmp;
    }

    private bool InBounds(int x, int y) => (uint)x < (uint)width && (uint)y < (uint)height;

    private int CountAliveNeighbors(int x, int y)
    {
        int c = 0;
        for (int k = 0; k < 8; ++k)
        {
            int nx = x + dx[k], ny = y + dy[k];
            if (InBounds(nx, ny) && state[nx, ny] != 0) c++;
        }
        return c;
    }

    private void CountNeighborsByPlayer(int x, int y, out int alive, out int p1, out int p2)
    {
        int a = 0, c1 = 0, c2 = 0;
        for (int k = 0; k < 8; ++k)
        {
            int nx = x + dx[k], ny = y + dy[k];
            if (!InBounds(nx, ny)) continue;
            byte s = state[nx, ny];
            if (s == 0) continue;
            a++;
            if (s == 1) c1++; else c2++;
        }
        alive = a; p1 = c1; p2 = c2;
    }

    public bool IsAllDead()
    {
        for (int x = 0; x < width; ++x)
        for (int y = 0; y < height; ++y)
            if (state[x, y] != 0) return false;
        return true;
    }
}

