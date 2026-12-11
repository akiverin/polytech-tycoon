using UnityEngine;

// Values 0–5 are stored in the original five-lesson saves.
internal enum OrientationStep { Off, Campus, Classroom, Grant, Growth, Day, Ledger, Skills, Investment, Faculty, Services, Save }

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
        if (state.orientation < OrientationStep.Off || state.orientation > OrientationStep.Save)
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
        else if (state.orientation == OrientationStep.Skills)
        {
            if (FirstStudyBranch().HasValue)
            {
                floors.CloseStudyDesk();
                SetOrientation(OrientationStep.Investment);
            }
            else if (!floors.ViewingSkills) SetOrientation(OrientationStep.Skills);
            else return false;
        }
        else if (state.orientation == OrientationStep.Ledger && !floors.ViewingFinances) SetOrientation(OrientationStep.Skills);
        else if (state.orientation == OrientationStep.Investment && !InvestmentOpen) SetOrientation(OrientationStep.Faculty);
        else if (state.orientation == OrientationStep.Faculty && !floors.ManagementVisible) SetOrientation(OrientationStep.Services);
        else if (state.orientation == OrientationStep.Services && !CampusServices.Blocked) SetOrientation(OrientationStep.Day);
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

    CampusSkill? FirstStudyBranch()
    {
        foreach (var node in CampusSkillTree.Nodes)
            if (node.Prerequisite==CampusSkill.Rectorate && floors.GameState.HasSkill(node.Id)) return node.Id;
        return null;
    }

    bool InvestmentOpen => floors.ViewingDiningCard || CampusProjects.Blocked || CampusTransitPanel.Blocked;

    void InspectInvestment()
    {
        var branch=FirstStudyBranch();
        if (branch==CampusSkill.Canteen) floors.VisitDiningCard();
        else
        {
            floors.Exit();
            if (branch==CampusSkill.Transit) CampusTransitPanel.Open();
            else CampusProjects.OpenVenue(CampusVenue.Park);
        }
    }

    void AdvanceOrientation()
    {
        if (changedFrame == Time.frameCount) return;
        CampusSound.Play("tap");
        var step=floors.GameState.orientation;
        switch (step)
        {
            case OrientationStep.Campus:
                floors.Enter(1); SetOrientation(OrientationStep.Classroom); return;
            case OrientationStep.Growth: SetOrientation(OrientationStep.Ledger); return;
            case OrientationStep.Day: SetOrientation(OrientationStep.Save); return;
            case OrientationStep.Save: SetOrientation(OrientationStep.Off); return;
        }

        // Release input before opening the same panels used in ordinary play.
        practicing=true;
        clock.SetRunning(Running);
        switch (step)
        {
            case OrientationStep.Classroom:
                if (!floors.ShowingFirstClassroom) floors.Enter(1);
                break;
            case OrientationStep.Grant: guideTasks.ShowTeachingGoals(); break;
            case OrientationStep.Ledger: floors.OpenFinances(); break;
            case OrientationStep.Skills:
                if (FirstStudyBranch().HasValue) { SetOrientation(OrientationStep.Investment); return; }
                floors.OpenSkills(); break;
            case OrientationStep.Investment: InspectInvestment(); break;
            case OrientationStep.Faculty: floors.OpenStaff(); break;
            case OrientationStep.Services: CampusServices.Show(); break;
        }
        changedFrame=Time.frameCount;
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
            "Первый грант, свой навык и проект", chooseGuided)) ChooseNewGame(true);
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

    static readonly (OrientationStep step, CampusIcon icon, string heading, string instruction, string detail, string action)[] Lessons =
    {
        (OrientationStep.Campus, CampusIcon.College, "Первый день ректора",
            "У пруда стоит корпус I. Там начнёт учиться ваша первая группа. Откроем аудиторию, получим грант и выберем, что появится в кампусе следующим.",
            "Во время подсказок часы стоят. Карту можно перетаскивать и приближать.", "Войти в корпус I"),
        (OrientationStep.Classroom, CampusIcon.Room, "Откройте аудиторию 1301",
            "На третьем этаже уже выбрана комната 1301. В её карточке нажмите «Открыть». Цена указана на кнопке.",
            "Вместе с первой аудиторией появится группа и преподаватель.", "К карточке аудитории"),
        (OrientationStep.Grant, CampusIcon.Tasks, "Заберите первый грант",
            "Аудитория открыта. Найдите задачу «Первая аудитория» и нажмите «Взять». Грант сразу поступит на счёт.",
            "Кнопка «Задачи» находится слева вверху. Плюс показывает, что награду уже можно забрать.", "К задачам"),
        (OrientationStep.Growth, CampusIcon.Desks, "Первая выручка",
            "Группа принесёт выручку, когда закончится пара. Добавляйте места в аудитории, если желающих больше, чем парт.",
            "Ещё одна аудитория позволит учиться второй группе. А за открытие комнат и другие достижения можно получать гранты.", "Дальше"),
        (OrientationStep.Ledger, CampusIcon.Wallet, "Прочитайте ведомость",
            "Откройте бухгалтерию. Сравните оплату занятий и гранты с расходами на оснащение. Строка «Остаток бюджета» покажет, сколько осталось на следующий проект.",
            "Внизу указан день выплаты окладов. Закройте ведомость крестиком, когда будете готовы.", "Открыть ведомость"),
        (OrientationStep.Skills, CampusIcon.Star, "Ваш первый навык",
            "У ректора уже есть очко. Выберите столовую, остановки или парк на первых ветвях от Ректората и нажмите «Изучить». Ваш выбор определит следующий шаг экскурсии.",
            "Каждый уровень приносит премию и очки. Их можно вложить в другую службу или пройти дальше по выбранной ветви.", "К дереву навыков"),
        (OrientationStep.Investment, CampusIcon.Projects, "От навыка к проекту",
            "Навык даёт право открыть объект. В карточке самого объекта указаны цена и условия. Осмотрите её и решите, тратить ли деньги сейчас.",
            "Для продолжения достаточно закрыть карточку. Остальные направления можно изучить позже.", "Осмотреть объект"),
        (OrientationStep.Faculty, CampusIcon.Staff, "Познакомьтесь с командой",
            "В Ректорате найдите первого преподавателя. Его карточка покажет назначение и условия развития. Новым группам тоже понадобятся преподаватели.",
            "Осмотрите состав и закройте окно крестиком. Нанимать кого-либо сейчас необязательно.", "В Ректорат"),
        (OrientationStep.Services, CampusIcon.Broom, "Кто следит за кампусом",
            "В «Службах» есть уборка, охрана и медпункт. Сравните стоимость найма и оклад, прежде чем брать сотрудника в штат.",
            "Если студент недоволен, нажмите на него и посмотрите причину. Вернуться к обучению можно крестиком в окне служб.", "Открыть службы"),
        (OrientationStep.Day, CampusIcon.Calendar, "Ритм учебного дня",
            "Кнопка рядом с часами меняет скорость. Ускорьте спокойный отрезок, затем вернитесь к ×1, чтобы проследить за группой на перемене.",
            "Режим ×3 доступен с уровня 5, ×4 — с уровня 10. При переходе в другую вкладку игра и радио встанут на паузу.", "Дальше"),
        (OrientationStep.Save, CampusIcon.Guide, "Сохраните свой кампус",
            "В паузе нажмите «Сохранить игру», выберите слот и дайте ему название. Так можно сравнить развитие разных веток с одной исходной точки.",
            "Загрузить любой слот можно из паузы и главного меню. Справка с правилами находится в Ректорате.", "Управлять кампусом")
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
        int page = System.Array.FindIndex(Lessons, entry => entry.step == floors.GameState.orientation);
        if (page < 0) return;
        var lesson = Lessons[page];
        if (lesson.step == OrientationStep.Investment)
            lesson.heading = FirstStudyBranch() switch { CampusSkill.Canteen => "Ваша столовая", CampusSkill.Transit => "Ваши остановки", _ => "Ваш парк" };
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
        CampusUI.Label(new Rect(70, 7, w-124, 21), "Обучение   ·   "+(page+1)+" / "+Lessons.Length, 12, CampusPalette.Mint, true);
        CampusUI.Label(new Rect(70, 28, w-121, 33), lesson.heading, w<345?18:21, CampusPalette.Paper, true);
        var pause = new Rect(w-48, 12, 39, 43);
        if (GUI.Button(pause, GUIContent.none, GUIStyle.none)) SetPause(true);
        CampusPalette.Tile(pause, CampusPalette.Teal);
        PauseIcon(new Rect(pause.x+13, pause.y+12, 13, 17), CampusPalette.Paper);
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
