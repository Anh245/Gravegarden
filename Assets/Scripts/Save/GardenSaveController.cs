using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(1000)]
public class GardenSaveController : MonoBehaviour
{
    [Header("Hệ thống trong scene")]
    [SerializeField] private BuildManager buildManager;
    [SerializeField] private PlayerWallet wallet;
    [SerializeField] private TownHallHealth defendedHall;
    [SerializeField] private WaveDirector waveDirector;
    [Header("Nhận diện kịch bản")]
    [SerializeField] private string scenarioId = "garden_v1";
    [Header("Giao diện")]
    [SerializeField] private Button saveButton;
    [SerializeField] private Button loadButton;
    [SerializeField] private TMP_Text statusText;

    [Header("Thông báo ngoại tuyến - tùy chọn, nếu dùng phải gán đủ 3 trường")]
    [SerializeField] private GameObject offlinePanel;
    [SerializeField] private TMP_Text offlineInfoText;
    [SerializeField] private Button offlineCloseButton;

    [SerializeField] private string mainMenuSceneName = "MainMenu";
    public bool DidRestoreCheckpoint { get; private set; }
    public GardenTutorialProgress.Step RestoredTutorialStep { get; private set; } = GardenTutorialProgress.Step.Complete;
    private int savedBalance;
    private bool checkpointDirty;
    private RectTransform statusToast;
    private float hideStatusAt;
    private TMP_Text offlineHeading;
    private TMP_Text offlineTotal;
    private TMP_Text offlineDuration;
    public bool CheckpointReady => initialized && isActiveAndEnabled;
    public bool IsOfflineDialogOpen => offlinePanel != null && offlinePanel.activeInHierarchy;
    public string LastMessage { get; private set; } = "";
    private long lastProcessedUtcTicks;
    private bool initialized;
    private bool busy;
    private int checkpointFrame = -10;
    public bool IsPreparationClockBlocked => busy || IsOfflineDialogOpen || Time.frameCount<=checkpointFrame+1;
    private bool hasFile;
    private bool autoSaveEnabled;
    public string SavePath => Path.Combine(Application.persistentDataPath, GardenCheckpointFormat.FileNameFor(scenarioId));
    private bool CanUse => initialized && !busy && isActiveAndEnabled && !SceneNavigator.IsTransitioning
        && buildManager.CheckpointReady && !buildManager.IsMovingBuilding && waveDirector.CanSaveCheckpoint
        && !defendedHall.IsDestroyed && Time.timeScale > 0f
        && (offlinePanel == null || !offlinePanel.activeInHierarchy);

    private void Start()
    {
        if (buildManager == null || wallet == null || defendedHall == null || waveDirector == null
            || saveButton == null || loadButton == null || statusText == null
            || !CheckpointValidator.IsValidId(scenarioId))
        {
            Debug.LogError("GardenSaveController: thiếu tham chiếu hoặc Scenario Id không hợp lệ.", this);
            enabled = false;
            return;
        }
        if (!buildManager.CheckpointReady || waveDirector.TotalWaveCount == 0)
        {
            Debug.LogError("GardenSaveController: BuildManager/WaveDirector chưa sẵn sàng. Kiểm tra Save Id và cấu hình.", this);
            enabled = false;
            return;
        }
        if (offlinePanel != null) offlinePanel.SetActive(false);
        bool anyOfflineUI = offlinePanel != null || offlineInfoText != null || offlineCloseButton != null;
        if (anyOfflineUI && (offlinePanel == null || offlineInfoText == null || offlineCloseButton == null))
        {
            Debug.LogError("GardenSaveController: gán đủ Offline Panel, Info Text và Close Button hoặc để trống cả ba.", this);
            enabled = false;
            return;
        }
        if (offlineCloseButton != null)
        {
            offlineCloseButton.onClick.AddListener(CloseOfflinePanel);
            AddOfflineCollectButton();
        }
        saveButton.onClick.AddListener(SaveCheckpoint);
        loadButton.onClick.AddListener(LoadCheckpoint);
        hasFile = File.Exists(SavePath) || File.Exists(SavePath + ".bak");
        initialized = true;
        buildManager.BuildingPlaced += OnBuildingPlaced;
        StyleStatusToast();
        UpdateButtons();
        GardenEntryMode entry = SceneNavigator.ConsumeEntry();
        if (entry == GardenEntryMode.NewGame)
        {
            autoSaveEnabled = true;
            TryAutoSave();
        }
        if (entry == GardenEntryMode.ContinueCheckpoint && !TryLoadCheckpoint())
        {
            string reason = "Không thể tiếp tục: " + LastMessage;
            if (!SceneNavigator.TryLoad(mainMenuSceneName, GardenEntryMode.None, out string error, reason))
                Debug.LogError(reason + " " + error, this);
        }
    }

    private void Update()
    {
        UpdateButtons();
        if (statusToast != null && Time.unscaledTime >= hideStatusAt)
            statusToast.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (!autoSaveEnabled || !waveDirector.CanSaveCheckpoint) return;
        if (wallet.Banlance != savedBalance || checkpointDirty) TryAutoSave();
    }

    public void MarkCheckpointDirty() => checkpointDirty = true;
    private void UpdateButtons()
    {
        if (saveButton != null) saveButton.interactable = CanUse;
        if (loadButton != null) loadButton.interactable = CanUse && hasFile;
    }

    private bool NoLivingEnemies()
    {
        foreach (EnemyHealth enemy in UnityEngine.Object.FindObjectsByType<EnemyHealth>())
            if (enemy.gameObject.scene == gameObject.scene && enemy.IsAlive) return false;
        return true;
    }

    public void SaveCheckpoint() => TrySaveCheckpoint();

    public bool TrySaveCheckpoint() => WriteCheckpoint(false);

    public void TryAutoSave() => AutoSave(false);
    public void SaveBeforeWave() => AutoSave(true);

    private void AutoSave(bool beforeWave)
    {
        if (autoSaveEnabled && initialized && !busy && !SceneNavigator.IsTransitioning
            && buildManager.CheckpointReady && !buildManager.IsMovingBuilding && waveDirector.CanSaveCheckpoint)
            WriteCheckpoint(true, beforeWave);
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) TryAutoSave();
    }

    private void OnApplicationQuit() => TryAutoSave();

    private bool WriteCheckpoint(bool automatic, bool beforeWave = false)
    {
        if ((!automatic && !CanUse) || !NoLivingEnemies()) { Show("Chỉ lưu được giữa hai đợt, khi không còn quái sống."); return false; }
        busy = true;
        if (!automatic) checkpointFrame = Time.frameCount;
        try
        {
            if (!BuildingCheckpointAdapter.TryCapture(buildManager, out BuildingSaveData[] buildings, out string error))
            { Show(error); return false; }
            SaveValidationContext context = BuildingCheckpointAdapter.CreateContext(buildManager, waveDirector, defendedHall, scenarioId);
            var data = new GardenSaveData { schemaVersion = GardenCheckpointFormat.Version, scenarioId = scenarioId,
                layoutSignature = context.LayoutSignature, waveSignature = context.WaveSignature,
                savedUtcTicks = OfflineProduction.CheckpointTimestamp(DateTime.UtcNow.Ticks, lastProcessedUtcTicks), balance = wallet.Banlance,
                hallHealth = defendedHall.CurrentHealth, hallMaxHealth = defendedHall.MaxHealth,
                completedWaves = waveDirector.CompletedWaveCount, expanded = waveDirector.HasExpansionUnlocked,
                chapterVictoryPending = waveDirector.ChapterVictoryPending,
                tutorialStepRecorded = true, tutorialStep = (int)waveDirector.CurrentTutorialStep,
                preparationRecorded = true, preparationSeconds = beforeWave ? 20d : waveDirector.CheckpointPreparationSeconds,
                halls = waveDirector.ExpansionController != null ? waveDirector.ExpansionController.CaptureCheckpointHalls()
                    : new[] { new HallSaveData { hallId=GardenCheckpointFormat.Heart, health=defendedHall.CurrentHealth, maxHealth=defendedHall.MaxHealth } },
                buildings = buildings };
            if (!CheckpointValidator.Validate(data, context, out error)) { Show(error); return false; }
            string json = JsonUtility.ToJson(data, true);
            if (!CheckpointFileStore.TryWrite(SavePath, json, out error)) { Show(error); return false; }
            lastProcessedUtcTicks = data.savedUtcTicks;
            hasFile = true;
            savedBalance = data.balance;
            checkpointDirty = false;
            if (!automatic) Show($"Đã lưu tiến độ • {buildings.Length} công trình", success: true);
            if (!automatic) Debug.Log("Bản lưu: " + SavePath, this);
            return true;
        }
        catch (Exception exception) { Show("Lưu thất bại: " + exception.Message); return false; }
        finally { busy = false; UpdateButtons(); }
    }

    public void LoadCheckpoint() => TryLoadCheckpoint();

    public bool TryLoadCheckpoint()
    {
        if (!CanUse || !NoLivingEnemies()) { Show("Chỉ tải được giữa hai đợt, khi không còn quái sống."); return false; }
        busy = true;
        checkpointFrame = Time.frameCount;
        float previousTimeScale = Time.timeScale;
        try
        {
            SaveValidationContext context = null;
            bool Validate(GardenSaveData candidate, out string validationError)
            {
                context = BuildingCheckpointAdapter.CreateContext(buildManager, waveDirector, defendedHall,
                    scenarioId, candidate != null && candidate.expanded);
                return CheckpointValidator.Validate(candidate, context, out validationError);
            }
            if (!CheckpointFileStore.TryReadCheckpoint(SavePath, Validate,
                out GardenSaveData data, out bool recovered, out string error))
            { Show(error); return false; }
            if (!OfflineProduction.TryCalculate(data, context, DateTime.UtcNow.Ticks,
                out GardenSaveData credited, out OfflineProductionReport report, out error))
            { Show(error); return false; }
            data = credited;
            Time.timeScale = 0f;
            foreach (BuildModeController mode in UnityEngine.Object.FindObjectsByType<BuildModeController>())
                if (mode.gameObject.scene == gameObject.scene) mode.ExitBuildMode();
            buildManager.CloseForCheckpoint();
            foreach (TowerUpgradeUI ui in UnityEngine.Object.FindObjectsByType<TowerUpgradeUI>()) ui.ClosePanel();
            foreach (ProducerUpgradeUI ui in UnityEngine.Object.FindObjectsByType<ProducerUpgradeUI>()) ui.ClosePanel();
            foreach (SupportUpgradeUI ui in UnityEngine.Object.FindObjectsByType<SupportUpgradeUI>()) ui.ClosePanel();
            string persistError = "";
            DistrictExpansionController expansion = waveDirector.ExpansionController;
            bool previousExpanded = expansion != null && expansion.IsExpanded;
            HallSaveData[] previousHalls = expansion != null ? expansion.CaptureCheckpointHalls() : null;
            bool PersistCredit()
            {
                string creditedJson = JsonUtility.ToJson(data, true);
                if (expansion != null && !expansion.TryApplyCheckpointState(data.expanded, data.halls, out persistError)) return false;
                if (!CheckpointFileStore.TryWrite(SavePath, creditedJson, out persistError, preserveBackup: recovered))
                {
                    if (expansion != null && !expansion.TryApplyCheckpointState(previousExpanded, previousHalls, out string rollbackError))
                        Debug.LogError("Không khôi phục được trạng thái khu sau lỗi ghi file: " + rollbackError, this);
                    return false;
                }
                lastProcessedUtcTicks = data.savedUtcTicks;
                return true;
            }
            if (!BuildingCheckpointAdapter.TryRestore(buildManager, data, out error, PersistCredit))
            { Show(string.IsNullOrEmpty(persistError) ? error : persistError); return false; }
            wallet.RestoreCheckpointBalance(data.balance);
            defendedHall.RestoreCheckpointHealth(data.hallHealth);
            waveDirector.RestoreCheckpointProgress(data.completedWaves, data.preparationRecorded, data.preparationSeconds, data.chapterVictoryPending);
            autoSaveEnabled = true;
            RestoredTutorialStep = data.tutorialStepRecorded
                ? (GardenTutorialProgress.Step)data.tutorialStep : GardenTutorialProgress.Step.Complete;
            waveDirector.RestoreTutorialStep(RestoredTutorialStep);
            savedBalance = data.balance;
            checkpointDirty = false;
            hasFile = true;
            DidRestoreCheckpoint = true;
            foreach (BoneProjectile projectile in UnityEngine.Object.FindObjectsByType<BoneProjectile>())
                if (projectile.gameObject.scene == gameObject.scene)
                { projectile.gameObject.SetActive(false); Destroy(projectile.gameObject); }
            Show($"Đã tải bản lưu • {data.buildings.Length} công trình", success: true);
            ShowOfflineReport(report);
            return true;
        }
        catch (Exception exception) { Show("Tải thất bại: " + exception.Message); return false; }
        finally { Time.timeScale = previousTimeScale; busy = false; UpdateButtons(); }
    }

    private void AddOfflineCollectButton()
    {
        var overlay = (RectTransform)offlinePanel.transform;
        overlay.anchoredPosition = Vector2.zero;
        var closeRect = (RectTransform)offlineCloseButton.transform;
        var panel = (RectTransform)closeRect.parent;
        GardenStatusLayout.Place(panel, Vector2.one * 0.5f, Vector2.zero, new Vector2(850, 500));
        offlineHeading = AddOfflineLabel(panel, "Offline Heading", 150, 60, 39, GardenStatusLayout.Gold);
        offlineTotal = AddOfflineLabel(panel, "Offline Total", 78, 64, 42, GardenStatusLayout.Gold);
        offlineDuration = AddOfflineLabel(panel, "Offline Duration", 20, 50, 23, GardenStatusLayout.Muted);
        GardenStatusLayout.Label(offlineInfoText, panel, Vector2.one * 0.5f, new Vector2(0, -65),
            new Vector2(650, 112), 25, Color.white);
        GardenStatusLayout.Place(closeRect, Vector2.one * 0.5f, new Vector2(0, -166), new Vector2(248, 62));
        Button collect = Instantiate(offlineCloseButton, closeRect.parent);
        var collectRect = (RectTransform)collect.transform;
        float offset = 136f;
        collectRect.anchoredPosition = closeRect.anchoredPosition - Vector2.right * offset;
        closeRect.anchoredPosition += Vector2.right * offset;
        TMP_Text collectLabel = collect.GetComponentInChildren<TMP_Text>(true);
        TMP_Text closeLabel = offlineCloseButton.GetComponentInChildren<TMP_Text>(true);
        if (collectLabel != null) collectLabel.text = "Thu hoạch";
        if (closeLabel != null) closeLabel.text = "Để sau";
        collect.onClick = new Button.ButtonClickedEvent();
        collect.onClick.AddListener(() =>
        {
            CloseOfflinePanel();
            FindAnyObjectByType<CollectAllController>()?.CollectOffline();
            TryAutoSave();
        });
    }

    private void ShowOfflineReport(OfflineProductionReport report)
    {
        if (waveDirector.ChapterVictoryPending || !report.ShouldShowPanel || offlinePanel == null || offlineInfoText == null || offlineCloseButton == null)
            return;
        TimeSpan span = TimeSpan.FromSeconds(report.ElapsedSeconds);
        string duration = span.TotalHours >= 1d
            ? $"{(int)span.TotalHours} giờ {span.Minutes} phút"
            : $"{span.Minutes} phút {span.Seconds} giây";
        offlineHeading.text = "Chào mừng trở lại";
        offlineTotal.text = $"+{report.TotalEarned:0.##} xu vào kho";
        offlineDuration.text = "Ngoại tuyến " + duration + (report.WasCapped ? "  •  Tối đa 8 giờ" : "");
        var text = new System.Text.StringBuilder();
        foreach (OfflineEarning earning in report.Earnings)
        {
            if (earning.Amount <= 0d) continue;
            if (text.Length > 0) text.AppendLine();
            text.Append($"{earning.DisplayName}   +{earning.Amount:0.##}");
        }
        offlineInfoText.text = text.ToString();
        statusToast?.gameObject.SetActive(false);
        offlinePanel.SetActive(true);
        offlinePanel.transform.SetAsLastSibling();
    }

    public void CloseOfflinePanel()
    {
        if (offlinePanel != null) offlinePanel.SetActive(false);
    }

    private TMP_Text AddOfflineLabel(RectTransform parent, string name, float y, float height, float size, Color color)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.font = offlineInfoText.font;
        GardenStatusLayout.Label(label, parent, Vector2.one * 0.5f, new Vector2(0, y),
            new Vector2(700, height), size, color);
        return label;
    }

    private void StyleStatusToast()
    {
        statusToast = GardenStatusLayout.Card(statusText.transform.parent, "Checkpoint Toast",
            Vector2.zero, new Vector2(242, 105), new Vector2(452, 52));
        GardenStatusLayout.Label(statusText, statusToast, Vector2.one * 0.5f, Vector2.zero,
            new Vector2(424, 46), 20, Color.white);
        statusText.overflowMode = TextOverflowModes.Ellipsis;
        statusText.textWrappingMode = TextWrappingModes.NoWrap;
        statusToast.gameObject.SetActive(false);
    }

    private void Show(string message, bool success = false)
    {
        LastMessage = message;
        if (statusToast != null)
        {
            statusText.text = message;
            statusText.color = success ? GardenStatusLayout.Gold : new Color(1f, 0.74f, 0.67f);
            hideStatusAt = Time.unscaledTime + (success ? 3f : 6f);
            statusToast.gameObject.SetActive(true);
        }
        Debug.Log("Lưu/Tải: " + message, this);
    }

    [ContextMenu("In đường dẫn lưu")]
    private void PrintSavePath() => Debug.Log(SavePath, this);

    private void OnBuildingPlaced(BuildingPlacement placement) => MarkCheckpointDirty();

    private void OnDestroy()
    {
        if (buildManager != null) buildManager.BuildingPlaced -= OnBuildingPlaced;
        if (offlineCloseButton != null) offlineCloseButton.onClick.RemoveListener(CloseOfflinePanel);
        if (saveButton != null) saveButton.onClick.RemoveListener(SaveCheckpoint);
        if (loadButton != null) loadButton.onClick.RemoveListener(LoadCheckpoint);
    }
}
