using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

[DefaultExecutionOrder(-100)]
internal sealed partial class CampusSession : MonoBehaviour
{
    enum ScreenMode { Title, Playing, Paused }
    enum Modal { None, Save, Load, NameSave, ConfirmNew, ConfirmLoad, NewStyle }
    static CampusSession instance;
    static bool playAfterReload;
    static AcademicState saveAfterReload;
    static readonly string[] TitleChoices = {"Продолжить", "Новая игра", "Загрузить игру", "Настройки"};

    readonly AcademicState[] saves = new AcademicState[AcademicState.ManualSaveCount + 1];
    ScreenMode mode;
    Modal modal;
    CampusFloors floors;
    CampusClock clock;
    CampusOptions options;
    bool ready, loading;
    bool foreground = true, pausedByFocus;
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern int CampusPageActive();
#else
    bool suspended;
#endif
    string status = "";
    bool saveFailed;
    int changedFrame = -1;
    int latestSlot = -1;
    int selectedSlot;
    int titleChoice;

    internal static bool AtTitle => instance && instance.mode == ScreenMode.Title;
    internal static bool HasGame => instance && instance.ready && !instance.loading && instance.mode != ScreenMode.Title;
    internal static bool InForeground => !instance || instance.foreground;
    internal static bool AudioSuspended => instance && (!instance.foreground || instance.pausedByFocus);
    internal static bool Running => InForeground && HasGame && instance.mode == ScreenMode.Playing && !instance.ReadingOrientation;
    internal static bool BlocksGame => instance && (!Running || instance.changedFrame == Time.frameCount);
    internal static bool ShowMapHud => Running && !CampusOptions.Blocked && !instance.floors.HasEscapeTarget &&
        !CampusTasks.Blocked && !CampusServices.Blocked && !CampusStudentCards.Opened && !CampusTransitPanel.Blocked &&
        (!CampusProjects.Blocked || CampusProjects.ShowHud);
    internal static bool WideMenu => CampusViewport.Safe.width / CampusOptions.PixelRatio >= 660 &&
        CampusViewport.Safe.width > CampusViewport.Safe.height * 1.15f;

    internal AcademicState Prepare()
    {
        instance = this;
        mode = playAfterReload ? ScreenMode.Playing : ScreenMode.Title;
        var saved = saveAfterReload;
        playAfterReload = false;
        saveAfterReload = null;
        return saved;
    }

    internal void Initialize(CampusWorld world, CampusFloors game, CampusClock campusClock, CampusOptions settings)
    {
        floors = game;
        clock = campusClock;
        options = settings;
        ready = true;
        if (AtTitle)
        {
            RefreshSaves();
            titleChoice = latestSlot >= 0 ? 0 : 1;
            world.ShowTitleView();
        }
        else
        {
            InitializeOrientation();
            SaveProgress(AcademicState.AutosaveSlot);
        }
        clock.SetRunning(Running);
#if UNITY_WEBGL && !UNITY_EDITOR
        SetForeground(CampusPageActive() != 0);
#else
        SetForeground(Application.isFocused && !suspended);
#endif
    }

    void Update()
    {
        if (!ready || loading || !foreground || CampusOptions.SettingsOpen) return;
        if (modal == Modal.NameSave) { UpdateSaveName(); return; }
        if (mode == ScreenMode.Playing && TrackOrientationAction()) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (modal != Modal.None) Back();
            else if (!AtTitle && (mode == ScreenMode.Paused || ReadingOrientation || !(floors.HasEscapeTarget || CampusTasks.Blocked || CampusServices.Blocked ||
                CampusProjects.Blocked || CampusTransitPanel.Blocked || CampusStudentCards.Opened || CampusStudentCards.ShowingReport))) SetPause(mode == ScreenMode.Playing);
            return;
        }
        if (modal == Modal.NewStyle)
        {
            if (Input.GetKeyDown(KeyCode.UpArrow)) chooseGuided = true;
            if (Input.GetKeyDown(KeyCode.DownArrow)) chooseGuided = false;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) ChooseNewGame(chooseGuided);
            return;
        }
        if (mode == ScreenMode.Playing && ReadingOrientation && changedFrame != Time.frameCount &&
            (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) AdvanceOrientation();
        if (!AtTitle || modal != Modal.None) return;
        if (Input.GetKeyDown(KeyCode.UpArrow)) MoveTitle(-1);
        if (Input.GetKeyDown(KeyCode.DownArrow)) MoveTitle(1);
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) ActivateTitle(titleChoice);
    }

    void MoveTitle(int direction)
    {
        do titleChoice = (titleChoice + direction + TitleChoices.Length) % TitleChoices.Length;
        while (!TitleEnabled(titleChoice));
    }

    bool TitleEnabled(int index) => index != 0 || latestSlot >= 0;

    void ActivateTitle(int index)
    {
        if (!TitleEnabled(index)) return;
        CampusSound.Play("tap");
        status = "";
        switch (index)
        {
            case 0: Reload(true, saves[latestSlot]); break;
            case 1:
                chooseGuided = true;
                modal = Modal.NewStyle;
                break;
            case 2: OpenSlots(Modal.Load); break;
            case 3: options.Open(); break;
        }
    }

    void SetPause(bool pause)
    {
        if (!foreground) return;
        mode = pause ? ScreenMode.Paused : ScreenMode.Playing;
        pausedByFocus = false;
        changedFrame = Time.frameCount;
        modal = Modal.None;
        status = "";
        clock.SetRunning(Running);
        CampusSound.Play("tap");
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [UnityEngine.Scripting.Preserve]
    public void SetWebPageActive(string active) => SetForeground(active == "1");
#else
    void OnApplicationFocus(bool focused) => SetForeground(focused && !suspended);
    void OnApplicationPause(bool paused)
    {
        suspended = paused;
        SetForeground(!paused && Application.isFocused);
    }
#endif

    void SetForeground(bool active)
    {
        if (!ready || foreground == active) return;
        bool wasRunning = mode == ScreenMode.Playing;
        foreground = active;
        changedFrame = Time.frameCount;
        if (!active)
        {
            if (wasRunning)
            {
                mode = ScreenMode.Paused;
                pausedByFocus = true;
            }
            CampusSound.SuspendForFocus();
        }
        clock.SetRunning(Running);
        if (!active && wasRunning) SaveProgress(AcademicState.AutosaveSlot);
    }

    void RefreshSaves()
    {
        latestSlot = -1;
        for (int slot = 0; slot < saves.Length; slot++)
        {
            saves[slot] = AcademicState.ReadSave(slot);
            if (saves[slot] != null && (latestSlot < 0 || saves[slot].savedUtcTicks > saves[latestSlot].savedUtcTicks))
                latestSlot = slot;
        }
    }

    void OpenSlots(Modal kind)
    {
        RefreshSaves();
        status = "";
        modal = kind;
    }

    void ChooseSlot(int slot)
    {
        selectedSlot = slot;
        status = "";
        CampusSound.Play("tap");
        if (modal == Modal.Save) BeginSaveName();
        else if (AtTitle) Reload(true, saves[slot]);
        else modal = Modal.ConfirmLoad;
    }

    void SaveSelectedSlot()
    {
        if (!SaveProgress(selectedSlot, ReadSaveName())) return;
        CloseSaveNameInput();
        RefreshSaves();
        modal = Modal.Save;
    }

    bool SaveProgress(int slot, string slotName = null)
    {
        try
        {
            floors.GameState.Save(slot, slotName);
            saveFailed = false;
            status = slot == AcademicState.AutosaveSlot ? "" : $"Слот {slot} сохранён";
            return true;
        }
        catch (PlayerPrefsException)
        {
            saveFailed = true;
            status = "Не удалось сохранить прогресс";
            return false;
        }
    }

    void Back()
    {
        status = "";
        if (modal == Modal.NameSave) CloseSaveNameInput();
        modal = modal switch
        {
            Modal.NameSave => Modal.Save,
            Modal.ConfirmLoad => Modal.Load,
            Modal.ConfirmNew => Modal.NewStyle,
            _ => Modal.None
        };
        CampusSound.Play("tap");
    }

    void Reload(bool play, AcademicState saved = null, bool guided = false)
    {
        guideAfterReload = guided;
        playAfterReload = play;
        saveAfterReload = saved;
        loading = true;
        var scene = SceneManager.GetActiveScene();
        try
        {
            if (SceneManager.LoadSceneAsync(scene.buildIndex) != null) return;
        }
        catch (System.ArgumentException) { }
        guideAfterReload = playAfterReload = loading = false;
        saveAfterReload = null;
        saveFailed = true;
        status = "Не удалось открыть кампус";
    }

    void OnDestroy()
    {
        CloseSaveNameInput();
        if (instance != this) return;
        instance = null;
        Time.timeScale = 1;
    }
}
