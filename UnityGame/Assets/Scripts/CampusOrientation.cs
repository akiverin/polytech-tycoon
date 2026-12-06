using UnityEngine;

internal enum OrientationStep { Off, Campus, Classroom, Grant, Growth, Day }

internal sealed partial class AcademicState
{
    // Missing from older saves, whose campuses open in ordinary play.
    public OrientationStep orientation;
}

internal sealed partial class CampusSession
{
    static bool guideAfterReload;
    bool chooseGuided, practicing;
    CampusTasks guideTasks;
    GUIStyle guideCopy;

    bool ReadingOrientation => floors && floors.GameState.orientation != OrientationStep.Off && !practicing;

    void ChooseNewGame(bool guided)
    {
        chooseGuided = guided;
        CampusSound.Play("tap");
        if (saves[AcademicState.AutosaveSlot] != null) modal = Modal.ConfirmNew;
        else Reload(true, guided: guided);
    }

    void InitializeOrientation()
    {
        var state = floors.GameState;
        guideTasks = GetComponent<CampusTasks>();
        if (guideAfterReload) state.orientation = OrientationStep.Campus;
        guideAfterReload = false;
        // A purchase and its autosave may precede the next frame of the tour.
        if (state.orientation == OrientationStep.Classroom && state.Get(AcademicState.FirstRoom) != null)
            state.orientation = OrientationStep.Grant;
        if (state.orientation == OrientationStep.Grant && state.GoalPaid("room-1301"))
            state.orientation = OrientationStep.Growth;
        if (state.orientation < OrientationStep.Off || state.orientation > OrientationStep.Day)
            state.orientation = OrientationStep.Off;
        if (state.orientation == OrientationStep.Classroom || state.orientation == OrientationStep.Grant)
            floors.Enter(1);
    }

    void SetOrientation(OrientationStep step)
    {
        practicing = false;
        floors.GameState.orientation = step;
        changedFrame = Time.frameCount;
        clock.SetRunning(Running);
        SaveProgress(AcademicState.AutosaveSlot);
    }

    bool TrackOrientationAction()
    {
        if (!practicing) return false;
        var state = floors.GameState;
        if (state.orientation == OrientationStep.Classroom)
        {
            if (state.Get(AcademicState.FirstRoom) != null) SetOrientation(OrientationStep.Grant);
            else if (!floors.ShowingFirstClassroom) SetOrientation(OrientationStep.Classroom);
            else return false;
        }
        else if (state.orientation == OrientationStep.Grant)
        {
            if (state.GoalPaid("room-1301"))
            {
                guideTasks.Close();
                SetOrientation(OrientationStep.Growth);
            }
            else if (!guideTasks.Showing) SetOrientation(OrientationStep.Grant);
            else return false;
        }
        else return false;
        return true;
    }

    void SkipOrientation()
    {
        if (practicing && floors.GameState.orientation == OrientationStep.Grant) guideTasks.Close();
        SetOrientation(OrientationStep.Off);
    }

    internal static void MarkOrientationButton(Rect button, OrientationStep step)
    {
        if (Event.current.type != EventType.Repaint || !instance || !instance.practicing ||
            instance.floors.GameState.orientation != step) return;
        Color rim = Color.Lerp(CampusPalette.Teal, CampusPalette.Mint, .47f+.25f*Mathf.Sin(Time.unscaledTime*3));
        CampusUI.Fill(new Rect(button.x-2,button.y-2,button.width+4,button.height+4),rim,4);
    }

    void AdvanceOrientation()
    {
        CampusSound.Play("tap");
        switch (floors.GameState.orientation)
        {
            case OrientationStep.Campus:
                floors.Enter(1);
                SetOrientation(OrientationStep.Classroom);
                break;
            case OrientationStep.Classroom:
            case OrientationStep.Grant:
                practicing = true;
                changedFrame = Time.frameCount;
                if (floors.GameState.orientation == OrientationStep.Classroom && !floors.ShowingFirstClassroom)
                    floors.Enter(1);
                if (floors.GameState.orientation == OrientationStep.Grant) guideTasks.ShowTeachingGoals();
                clock.SetRunning(Running);
                break;
            case OrientationStep.Growth:
                SetOrientation(OrientationStep.Day);
                break;
            case OrientationStep.Day:
                SetOrientation(OrientationStep.Off);
                break;
        }
    }

    void DrawNewGameChoice(float width, float height)
    {
        CampusPalette.ModalBackground(width, height);
        float w = Mathf.Min(width-24, 444);
        const float h = 264;
        GUI.BeginGroup(new Rect((width-w)/2, (height-h)/2, w, h+6));
        Plate(new Rect(0, 0, w, h));
        CampusUI.Label(new Rect(20, 12, w-40, 35), "Новая игра", 27, CampusPalette.Paper, true);
        var guided = new Rect(14, 58, w-28, 69);
        var free = new Rect(14, 135, w-28, 69);
        var pointer = Event.current.mousePosition;
        if (pointer != previousPointer)
        {
            previousPointer=pointer;
            if (guided.Contains(pointer)) chooseGuided=true;
            else if (free.Contains(pointer)) chooseGuided=false;
        }
        if (StartOption(guided, CampusIcon.Guide, "С обучением",
            "Освоить кампус и получить первый грант", chooseGuided)) ChooseNewGame(true);
        if (StartOption(free, CampusIcon.College, "Без обучения",
            "Сразу приступить к управлению", !chooseGuided)) ChooseNewGame(false);
        if (MenuButton(new Rect(14, 215, 95, 34), "‹ Назад", Secondary, CampusPalette.Paper, 14)) Back();
        GUI.EndGroup();
    }

    static bool StartOption(Rect rect, CampusIcon icon, string title, string detail, bool selected)
    {
        bool hit = GUI.Button(rect, GUIContent.none, GUIStyle.none);
        bool bright = selected;
        Color ink = bright ? CampusPalette.Navy : CampusPalette.Paper;
        CampusPalette.Tile(rect, bright ? CampusPalette.Sun : Secondary);
        CampusPalette.Icon(new Rect(rect.x+10, rect.y+11, 45, 45), icon);
        float textWidth = rect.width-77;
        CampusUI.Label(new Rect(rect.x+64, rect.y+7, textWidth, 28), title, 20, ink, true);
        CampusUI.Label(new Rect(rect.x+64, rect.y+35, textWidth, 24), detail, textWidth<240?11:13, ink);
        return hit;
    }

    static readonly (CampusIcon icon, string heading, string instruction, string detail, string action)[] Lessons =
    {
        (CampusIcon.College, "Первый день ректора",
            "Ваша первая цель — открыть аудиторию и провести пару. Начнём в корпусе I у пруда.",
            "Нажимайте на корпус, чтобы войти. Карту можно перетаскивать и приближать.", "Войти в корпус I"),
        (CampusIcon.Room, "Откройте аудиторию 1301",
            "На третьем этаже уже выбрана нужная комната. В её карточке нажмите «Открыть» — рядом указана цена.",
            "Первый преподаватель займёт аудиторию автоматически. Деньги за обучение поступят после пары.", "К карточке аудитории"),
        (CampusIcon.Tasks, "Заберите первый грант",
            "Аудитория открыта. В задачах ректората найдите «Первая аудитория» и нажмите «Взять». Грант сразу поступит на счёт.",
            "Кнопка «Задачи» находится слева вверху. Число со знаком плюс показывает доступные награды.", "К задачам"),
        (CampusIcon.Desks, "Куда вложить выручку",
            "Увеличьте число мест в 1301, чтобы больше студентов приносили доход. Следующая аудитория даст место второй группе.",
            "Баланс открывает бухгалтерию. В «Ректорате» работают с преподавателями, в «Службах» нанимают персонал, а в «Проектах» развивают кампус.", "Дальше"),
        (CampusIcon.Calendar, "Ваш учебный день",
            "Кнопка рядом с часами меняет скорость. Режим ×3 откроется на уровне 5, ×4 — на уровне 10.",
            "Нажмите паузу, чтобы сохранить игру в именованный слот. Загрузить его можно в паузе или главном меню. Подробные правила есть в «Справочнике».", "Управлять кампусом")
    };

    float CopyHeight(string value, float width, int size, Color ink)
    {
        guideCopy ??= new GUIStyle(GUI.skin.label) { font=CampusWorld.Typeface, wordWrap=true,
            padding=new RectOffset(0,0,0,0), alignment=TextAnchor.UpperLeft };
        guideCopy.fontSize=size;
        guideCopy.normal.textColor=ink;
        return Mathf.Ceil(guideCopy.CalcHeight(new GUIContent(value), width));
    }

    void DrawOrientation(float width, float height)
    {
        int page = (int)floors.GameState.orientation - 1;
        var lesson = Lessons[page];
        float w = Mathf.Min(402, width-20);
        float bodyWidth = w-40;
        float mainHeight = CopyHeight(lesson.instruction, bodyWidth, 16, CampusPalette.Navy);
        float detailHeight = CopyHeight(lesson.detail, bodyWidth, 14, CampusPalette.Quiet);
        float h = 176 + mainHeight + detailHeight;
        float x = width > 730 ? 22 : (width-w)/2;
        float y = height-h-16;
        GUI.BeginGroup(new Rect(x, y, w, h+5));
        CampusPalette.Tile(new Rect(0, 0, w, h), CampusPalette.Paper);
        CampusPalette.Tile(new Rect(2, 2, w-4, 69), CampusPalette.Navy);
        CampusPalette.Tile(new Rect(13, 12, 47, 47), CampusPalette.Teal);
        CampusPalette.Icon(new Rect(18, 17, 37, 37), lesson.icon);
        CampusUI.Label(new Rect(70, 7, w-82, 21), "Обучение   ·   "+(page+1)+" / "+Lessons.Length, 12, CampusPalette.Mint, true);
        CampusUI.Label(new Rect(70, 28, w-83, 33), lesson.heading, w<345?18:21, CampusPalette.Paper, true);
        float tick = (w-8)/Lessons.Length;
        for (int i=0; i<Lessons.Length; i++)
            CampusUI.Fill(new Rect(4+i*tick, 69, tick-1, 3), i<=page?CampusPalette.Teal:CampusPalette.Line,0);
        float top = 84;
        CopyHeight(lesson.instruction,bodyWidth,16,CampusPalette.Navy);
        GUI.Label(new Rect(20,top,bodyWidth,mainHeight),lesson.instruction,guideCopy);
        top+=mainHeight+11;
        CopyHeight(lesson.detail,bodyWidth,14,CampusPalette.Quiet);
        GUI.Label(new Rect(20,top,bodyWidth,detailHeight),lesson.detail,guideCopy);
        if (MenuButton(new Rect(12,h-53,w-126,39),lesson.action,CampusPalette.Sun,CampusPalette.Navy,w<345?14:16))
            AdvanceOrientation();
        if (MenuButton(new Rect(w-105,h-53,93,39),"Пропустить",CampusUI.Soft,CampusPalette.Navy,13))
        {
            SkipOrientation();
            CampusSound.Play("tap");
        }
        GUI.EndGroup();
    }
}
