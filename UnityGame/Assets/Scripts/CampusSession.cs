using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
internal sealed class CampusSession : MonoBehaviour
{
    enum ScreenMode { Title, Playing, Paused }
    static CampusSession instance;
    static bool startFresh;
    static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");
    static readonly Color32 Panel = new(39, 39, 66, 250);
    static readonly Color32 Secondary = new(67, 69, 103, 255);
    static readonly Color32 Disabled = new(57, 57, 79, 255);
    ScreenMode mode;
    CampusWorld world;
    CampusFloors floors;
    CampusClock clock;
    CampusOptions options;
    bool ready, hasSave, confirmNew, loading;
    string status = "";
    int changedFrame = -1;

    internal static bool AtTitle => instance && instance.mode == ScreenMode.Title;
    internal static bool HasGame => instance && instance.ready && !instance.loading && instance.mode != ScreenMode.Title;
    internal static bool Running => HasGame && instance.mode == ScreenMode.Playing;
    internal static bool BlocksGame => instance && (!Running || instance.changedFrame == Time.frameCount);
    internal static bool WideMenu => Screen.width / CampusOptions.PixelRatio >= 660 && Screen.width > Screen.height * 1.15f;

    internal AcademicState Prepare()
    {
        instance = this;
        mode = startFresh ? ScreenMode.Playing : ScreenMode.Title;
        var saved = startFresh ? null : AcademicState.ReadSave();
        startFresh = false;
        hasSave = saved != null;
        return saved;
    }

    internal void Initialize(CampusWorld campus, CampusFloors game, CampusClock campusClock, CampusOptions settings)
    {
        world = campus;
        floors = game;
        clock = campusClock;
        options = settings;
        ready = true;
        if (AtTitle) world.ShowTitleView();
        else SaveProgress();
        clock.SetRunning(Running);
    }

    void Update()
    {
        if (!ready || loading || CampusOptions.SettingsOpen || !Input.GetKeyDown(KeyCode.Escape)) return;
        if (AtTitle) { confirmNew = false; return; }
        if (Running && (floors.RankingVisible || CampusTasks.Blocked || CampusServices.Blocked ||
            CampusProjects.Blocked || CampusTransitPanel.Blocked || CampusStudentCards.Opened)) return;
        SetPause(Running);
    }

    void SetPause(bool pause)
    {
        mode = pause ? ScreenMode.Paused : ScreenMode.Playing;
        changedFrame = Time.frameCount;
        status = "";
        clock.SetRunning(!pause);
        CampusSound.Play("tap");
    }

    void EnterCampus()
    {
        mode = ScreenMode.Playing;
        changedFrame = Time.frameCount;
        world.ShowExterior(true);
        clock.SetRunning(true);
        SaveProgress();
        CampusSound.Play("tap");
    }

    bool SaveProgress()
    {
        try
        {
            floors.GameState.Save();
            status = "Прогресс сохранён";
            return true;
        }
        catch (PlayerPrefsException)
        {
            status = "Не удалось сохранить прогресс";
            return false;
        }
    }

    void Reload(bool newGame)
    {
        startFresh = newGame;
        loading = true;
        var scene = SceneManager.GetActiveScene();
        try
        {
            if (SceneManager.LoadSceneAsync(scene.buildIndex) != null) return;
        }
        catch (System.ArgumentException) { }
        startFresh = loading = false;
        status = "Не удалось открыть кампус";
    }

    void OnDestroy()
    {
        if (instance != this) return;
        instance = null;
        Time.timeScale = 1;
    }

    void OnGUI()
    {
        if (!ready || CampusOptions.SettingsOpen) return;
        var matrix = GUI.matrix;
        int depth = GUI.depth;
        float scale = Mathf.Min(CampusOptions.InterfaceScale, Screen.height / 345f);
        float width = Screen.width / scale, height = Screen.height / scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        GUI.depth = -110;
        try
        {
            if (loading)
            {
                CampusPalette.ModalBackground(width, height);
                CampusUI.Label(new Rect(0, 0, width, height), "Открываем кампус…", 22, CampusPalette.Paper, true, TextAnchor.MiddleCenter);
            }
            else if (AtTitle && !confirmNew) DrawTitle(width, height);
            else if (AtTitle) DrawConfirmation(width, height);
            else if (!Running) DrawPause(width, height);
            else DrawPauseButton(width);
        }
        finally { GUI.matrix = matrix; GUI.depth = depth; }
    }

    static void Plate(Rect rect)
    {
        CampusUI.Fill(new Rect(rect.x, rect.y + 5, rect.width, rect.height), new Color32(22, 21, 33, 155), 13);
        CampusUI.Fill(rect, Panel, 13);
        CampusUI.Fill(new Rect(rect.x + 14, rect.y, rect.width - 28, 2), CampusPalette.Peach, 1);
    }

    static void DrawTitleMark(Rect rect)
    {
        CampusPalette.Tile(new Rect(rect.x, rect.y + 12, 41, 41), CampusPalette.Sun);
        CampusPalette.Icon(new Rect(rect.x + 10, rect.y + 22, 21, 21), CampusIcon.College);
        var title = new Rect(rect.x + 53, rect.y, rect.width - 53, 65);
        int size = Mathf.Min(35, Mathf.FloorToInt(title.width / 8.45f));
        CampusUI.Label(title, "Polytech Tycoon", size, CampusPalette.Paper, true);
    }

    void DrawTitle(float width, float height)
    {
        bool wide = WideMenu;
        float panelWidth = Mathf.Min(wide ? 363 : 402, width - 28);
        float left = wide ? Mathf.Max(14, width * .052f) : (width - panelWidth) / 2;
        var title = new Rect(left, wide ? (height-291)/2 : 18, panelWidth, 74);
        var menu = new Rect(left, wide ? title.yMax : height - 220, panelWidth, 203);
        Plate(wide ? new Rect(left, title.y, panelWidth, menu.yMax-title.y) : title);
        if (!wide) Plate(menu);
        DrawTitleMark(new Rect(title.x + 16, title.y + 3, title.width - 32, title.height));
        if (wide) CampusUI.Fill(new Rect(left + 16, title.yMax - 3, panelWidth - 32, 1), Secondary, 0);

        float x = left + 15, w = panelWidth - 30, y = menu.y + 11;
        if (hasSave && MenuButton(new Rect(x, y, w, 46), "Продолжить", CampusPalette.Sun, CampusPalette.Navy)) EnterCampus();
        if (!hasSave) DrawDisabled(new Rect(x, y, w, 46), "Продолжить");
        var summary = hasSave ? $"День {CampusClock.DayIndex}   ·   Ур. {floors.UniversityLevel}   ·   {floors.Balance.ToString("N0", Russian)} ₽" : "Нет сохранения";
        CampusUI.Label(new Rect(x + 1, y + 48, w - 2, 20), summary, 13, CampusUI.Soft, false, TextAnchor.MiddleCenter);
        if (MenuButton(new Rect(x, y + 75, w, 43), "Новая игра", hasSave ? Secondary : CampusPalette.Sun,
            hasSave ? CampusPalette.Paper : CampusPalette.Navy))
        {
            if (hasSave) { confirmNew = true; status = ""; CampusSound.Play("tap"); }
            else EnterCampus();
        }
        if (MenuButton(new Rect(x, y + 124, w, 42), "Настройки", Secondary, CampusPalette.Paper)) options.Open();
        CampusUI.Label(new Rect(x, y + 169, w, 16), status, 12, CampusPalette.Mint, false, TextAnchor.MiddleCenter);
    }

    void DrawPauseButton(float width)
    {
        var box = new Rect(width - 48, 11, 37, 36);
        bool pressed = GUI.Button(box, new GUIContent("", "Пауза  ·  Esc"), GUIStyle.none);
        CampusPalette.Tile(box, box.Contains(Event.current.mousePosition) ? Secondary : CampusPalette.Navy);
        PauseIcon(new Rect(box.x + 12, box.y + 9, 13, 14), CampusPalette.Paper);
        if (pressed) SetPause(true);
    }

    static void PauseIcon(Rect rect, Color ink)
    {
        CampusUI.Fill(new Rect(rect.x, rect.y, rect.width / 3, rect.height), ink, 1);
        CampusUI.Fill(new Rect(rect.xMax - rect.width / 3, rect.y, rect.width / 3, rect.height), ink, 1);
    }

    void DrawPause(float width, float height)
    {
        CampusPalette.ModalBackground(width, height);
        float w = Mathf.Min(width - 28, 392);
        var rect = new Rect((width-w)/2, (height-319)/2, w, 319);
        Plate(rect);
        GUI.BeginGroup(rect);
        CampusPalette.Tile(new Rect(15, 15, 45, 45), CampusPalette.Sun);
        PauseIcon(new Rect(31, 26, 13, 19), CampusPalette.Navy);
        CampusUI.Label(new Rect(72, 10, w - 88, 34), "Пауза", 27, CampusPalette.Paper, true);
        CampusUI.Label(new Rect(73, 42, w - 89, 20), $"День {CampusClock.DayIndex}   ·   {CampusClock.TimeLabel}", 14, CampusUI.Soft);
        float inner = w - 30;
        if (MenuButton(new Rect(15, 77, inner, 47), "Продолжить", CampusPalette.Sun, CampusPalette.Navy)) SetPause(false);
        if (MenuButton(new Rect(15, 130, inner, 43), "Сохранить игру", CampusPalette.Mint, CampusPalette.Navy))
        {
            SaveProgress();
            CampusSound.Play("tap");
        }
        if (MenuButton(new Rect(15, 179, inner, 43), "Настройки", Secondary, CampusPalette.Paper)) options.Open();
        if (MenuButton(new Rect(15, 228, inner, 43), "В главное меню", Secondary, CampusPalette.Paper) && SaveProgress())
        {
            CampusSound.Play("tap");
            Reload(false);
        }
        CampusUI.Label(new Rect(15, 280, inner, 25), status, 14, CampusPalette.Mint, false, TextAnchor.MiddleCenter);
        GUI.EndGroup();
    }

    void DrawConfirmation(float width, float height)
    {
        CampusPalette.ModalBackground(width, height);
        float w = Mathf.Min(width - 28, 396);
        var rect = new Rect((width-w)/2, (height-199)/2, w, 199);
        Plate(rect);
        GUI.BeginGroup(rect);
        CampusUI.Label(new Rect(17, 15, w - 34, 36), "Начать новую игру?", 25, CampusPalette.Paper, true);
        CampusUI.Label(new Rect(17, 58, w - 34, 23), "Новая игра заменит сохранение.", 15, CampusUI.Soft);
        if (MenuButton(new Rect(14, 96, w - 28, 42), "Отмена", Secondary, CampusPalette.Paper))
        {
            confirmNew = false;
            CampusSound.Play("tap");
        }
        if (MenuButton(new Rect(14, 145, w - 28, 42), "Начать заново", CampusPalette.Peach, CampusPalette.Navy)) Reload(true);
        GUI.EndGroup();
    }

    static bool MenuButton(Rect rect, string title, Color fill, Color ink)
        => CampusUI.Button(rect, title, fill, ink, 17);

    static void DrawDisabled(Rect rect, string title)
    {
        CampusPalette.Tile(rect, Disabled);
        CampusUI.Label(rect, title, 17, new Color32(177, 175, 190, 255), true, TextAnchor.MiddleCenter);
    }
}
