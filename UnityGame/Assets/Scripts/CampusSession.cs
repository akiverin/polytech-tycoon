using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
internal sealed partial class CampusSession : MonoBehaviour
{
    enum ScreenMode { Title, Playing, Paused }
    enum Modal { None, Save, Load, ConfirmNew, ConfirmOverwrite, ConfirmLoad }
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
    string status = "";
    bool saveFailed;
    int changedFrame = -1;
    int latestSlot = -1;
    int selectedSlot;
    int titleChoice;

    internal static bool AtTitle => instance && instance.mode == ScreenMode.Title;
    internal static bool HasGame => instance && instance.ready && !instance.loading && instance.mode != ScreenMode.Title;
    internal static bool Running => HasGame && instance.mode == ScreenMode.Playing;
    internal static bool BlocksGame => instance && (!Running || instance.changedFrame == Time.frameCount);
    internal static bool WideMenu => Screen.width / CampusOptions.PixelRatio >= 660 && Screen.width > Screen.height * 1.15f;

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
        else SaveProgress(AcademicState.AutosaveSlot);
        clock.SetRunning(Running);
    }

    void Update()
    {
        if (!ready || loading || CampusOptions.SettingsOpen) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (modal != Modal.None) Back();
            else if (!AtTitle && (!Running || !(floors.RankingVisible || CampusTasks.Blocked || CampusServices.Blocked ||
                CampusProjects.Blocked || CampusTransitPanel.Blocked || CampusStudentCards.Opened))) SetPause(Running);
            return;
        }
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
                if (saves[AcademicState.AutosaveSlot] != null) modal = Modal.ConfirmNew;
                else Reload(true);
                break;
            case 2: OpenSlots(Modal.Load); break;
            case 3: options.Open(); break;
        }
    }

    void SetPause(bool pause)
    {
        mode = pause ? ScreenMode.Paused : ScreenMode.Playing;
        changedFrame = Time.frameCount;
        modal = Modal.None;
        status = "";
        clock.SetRunning(!pause);
        CampusSound.Play("tap");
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
        if (modal == Modal.Save)
        {
            if (saves[slot] != null) modal = Modal.ConfirmOverwrite;
            else SaveSelectedSlot();
        }
        else if (AtTitle) Reload(true, saves[slot]);
        else modal = Modal.ConfirmLoad;
    }

    void SaveSelectedSlot()
    {
        bool saved = SaveProgress(selectedSlot);
        if (saved) RefreshSaves();
        modal = Modal.Save;
    }

    bool SaveProgress(int slot)
    {
        try
        {
            floors.GameState.Save(slot);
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
        modal = modal switch
        {
            Modal.ConfirmOverwrite => Modal.Save,
            Modal.ConfirmLoad => Modal.Load,
            _ => Modal.None
        };
        CampusSound.Play("tap");
    }

    void Reload(bool play, AcademicState saved = null)
    {
        playAfterReload = play;
        saveAfterReload = saved;
        loading = true;
        var scene = SceneManager.GetActiveScene();
        try
        {
            if (SceneManager.LoadSceneAsync(scene.buildIndex) != null) return;
        }
        catch (System.ArgumentException) { }
        playAfterReload = loading = false;
        saveAfterReload = null;
        saveFailed = true;
        status = "Не удалось открыть кампус";
    }

    void OnDestroy()
    {
        if (instance != this) return;
        instance = null;
        Time.timeScale = 1;
    }
}
