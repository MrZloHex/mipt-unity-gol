using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class LifeUI : MonoBehaviour
{
    [Header("Refs")]
    public LifeGrid  grid;
    public LifeInput input;

    [Header("Buttons")]
    public Button btnPlayPause;
    public Button btnStep;
    public Button btnClear;
    public Button btnRandom;
    public Button btnStartPvP;
    public Button btnEndMatch;

    [Header("Sliders")]
    public Slider sldSpeed;
    public Slider sldDensity;

    [Header("Dropdowns")]
    public TMP_Dropdown ddMode;
    public TMP_Dropdown ddPattern;

    [Header("Texts")]
    public TMP_Text txtInfo;
    public TMP_Text txtScore;
    public TMP_Text txtPhase;

    [Header("Result Panel")]
    public GameObject resultPanel;
    public TMP_Text   resultText;
    public Button     resultBtn;

    void Start()
    {
        if (grid != null)
        {
            grid.OnScoreChanged += RefreshScore;
            grid.OnPhaseChanged += RefreshPhase;
            grid.OnMatchEnded   += OnMatchEnded;
        }

        if (sldSpeed != null)
        {
            sldSpeed.minValue = 0.02f;
            sldSpeed.maxValue = 0.8f;
            sldSpeed.value    = grid.stepDelaySec;
            sldSpeed.onValueChanged.AddListener(v => grid.stepDelaySec = v);
        }
        if (sldDensity != null)
        {
            sldDensity.minValue = 0.02f;
            sldDensity.maxValue = 0.8f;
            sldDensity.value    = 0.25f;
        }

        if (btnPlayPause != null) btnPlayPause.onClick.AddListener(OnPlayPause);
        if (btnStep      != null) btnStep.onClick.AddListener(grid.StepOnce);
        if (btnClear     != null) btnClear.onClick.AddListener(grid.ClearAll);
        if (btnRandom    != null) btnRandom.onClick.AddListener(() => grid.RandomFill(sldDensity.value));
        if (btnStartPvP  != null) btnStartPvP.onClick.AddListener(OnStartPvP);
        if (btnEndMatch  != null) btnEndMatch.onClick.AddListener(EndMatchNow);

        if (ddMode != null)
        {
            ddMode.ClearOptions();
            ddMode.AddOptions(new System.Collections.Generic.List<string> { "Classic", "PvP" });
            ddMode.onValueChanged.AddListener(OnModeChanged);
            ddMode.value = (grid.mode == LifeMode.Classic) ? 0 : 1;
        }

        if (ddPattern != null)
        {
            ddPattern.ClearOptions();
            ddPattern.AddOptions(new System.Collections.Generic.List<string>(Patterns.Presets.Keys));
            ddPattern.onValueChanged.AddListener(i =>
            {
                var name = ddPattern.options[i].text;
                input.SetPattern(name);
            });
            ddPattern.value = 0;
            input.SetPattern("None");
        }

        RefreshScore();
        RefreshPhase();
        UpdateInfo();
        if (resultPanel != null) resultPanel.SetActive(false);
        if (resultBtn   != null) resultBtn.onClick.AddListener(CloseResultPanel);
    }

    void Update()
    {
        UpdateInfo();
    }

    private void UpdateInfo()
    {
        if (txtInfo == null || grid == null) return;
        txtInfo.text = $"Mode: {grid.mode} | Running: {grid.running}";
    }

    private void RefreshScore()
    {
        if (txtScore == null) return;
        txtScore.text = $"Score\nP1: {grid.p1Score}\nP2: {grid.p2Score}";
    }

    private void RefreshPhase()
    {
        if (txtPhase == null) return;

        if (grid.mode == LifeMode.PvP)
        {
            if (grid.pvpPlacementPhase)
            {
                txtPhase.text = $"PvP Placement - Player {grid.currentPlayer} turn\nP1 tokens: {grid.p1TokensLeft} | P2 tokens: {grid.p2TokensLeft}";
            }
            else
            {
                txtPhase.text = "";
            }
        }
        else
        {
            txtPhase.text = "";
        }
    }

    private void OnMatchEnded()
    {
        if (resultPanel == null || resultText == null) return;
        string winner;
        if (grid.p1Score > grid.p2Score) winner = "Player 1 wins!";
        else if (grid.p2Score > grid.p1Score) winner = "Player 2 wins!";
        else winner = "Draw!";
        resultText.text = $"Match Over\n{winner}\nP1: {grid.p1Score} | P2: {grid.p2Score}";
        resultPanel.SetActive(true);
    }

    private void CloseResultPanel()
    {
        if (resultPanel != null) resultPanel.SetActive(false);
    }

    private void OnPlayPause()
    {
        // Если PvP и идёт расстановка — начинаем ран
        if (grid.mode == LifeMode.PvP && grid.pvpPlacementPhase)
            grid.StartPvPRun();
        else
            grid.ToggleRun();
    }

    private void OnStartPvP()
    {
        grid.StartPvPPlacement();
    }

    private void OnModeChanged(int idx)
    {
        var newMode = (idx == 0) ? LifeMode.Classic : LifeMode.PvP;
        if (newMode == LifeMode.Classic)
        {
            grid.mode = LifeMode.Classic;
            grid.pvpPlacementPhase = false;
            grid.running = false;
        }
        else
        {
            grid.mode = LifeMode.PvP;
            grid.StartPvPPlacement();
        }
        RefreshPhase();
        UpdateInfo();
    }

    private void EndMatchNow()
    {
        grid.running = false;
        grid.OnMatchEnded?.Invoke();
    }
}

