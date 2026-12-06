using System;
using System.Globalization;
using UnityEngine;

internal sealed partial class CampusSession
{
    static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");
    static readonly Color32 Panel = new(25, 38, 55, 250);
    static readonly Color32 Secondary = new(48, 68, 87, 255);
    static readonly Color32 Disabled = new(42, 52, 65, 255);
    static readonly Color32 Muted = new(172, 190, 188, 255);
    static Texture2D logo, shadeLeft, shadeTop, shadeBottom;
    Vector2 previousPointer;

    void OnGUI()
    {
        if (!ready) return;
        var matrix = GUI.matrix;
        int depth = GUI.depth;
        float scale = Mathf.Min(CampusOptions.InterfaceScale, Screen.height / 450f);
        float width = Screen.width / scale, height = Screen.height / scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        GUI.depth = -110;
        try
        {
            if (AtTitle && !loading) DrawTitleBackdrop(width, height);
            if (CampusOptions.SettingsOpen) return;
            if (loading)
            {
                CampusPalette.ModalBackground(width, height);
                CampusUI.Label(new Rect(0, 0, width, height), "Открываем кампус…", 22, CampusPalette.Paper, true, TextAnchor.MiddleCenter);
            }
            else if (modal == Modal.Save || modal == Modal.Load) DrawSlots(width, height);
            else if (modal == Modal.NewStyle) DrawNewGameChoice(width, height);
            else if (modal != Modal.None) DrawConfirmation(width, height);
            else if (AtTitle) DrawTitle(width, height);
            else if (mode == ScreenMode.Paused) DrawPause(width, height);
            else if (ReadingOrientation)
            {
                DrawOrientation(width, height);
                DrawPauseButton(Screen.width / CampusOptions.InterfaceScale, CampusOptions.InterfaceScale);
            }
            else DrawPauseButton(Screen.width / CampusOptions.InterfaceScale, CampusOptions.InterfaceScale);
        }
        finally { GUI.matrix = matrix; GUI.depth = depth; }
    }

    static Texture2D Shade(bool horizontal, bool reverse, byte opacity)
    {
        const int steps = 64;
        var texture = new Texture2D(horizontal ? steps : 1, horizontal ? 1 : steps, TextureFormat.RGBA32, false)
            { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        var colors = new Color32[steps];
        for (int i = 0; i < steps; i++)
        {
            float x = (float)i / (steps - 1);
            if (reverse) x = 1 - x;
            colors[i] = new Color32(16, 25, 36, (byte)(opacity * Mathf.SmoothStep(1, 0, x)));
        }
        texture.SetPixels32(colors);
        texture.Apply(false, true);
        return texture;
    }

    static void DrawTitleBackdrop(float width, float height)
    {
        if (Event.current.type != EventType.Repaint) return;
        // Settings draw above the vignette and keep the live campus visible behind them.
        int depth = GUI.depth;
        GUI.depth = 95;
        if (WideMenu)
        {
            if (!shadeLeft) shadeLeft = Shade(true, false, 252);
            GUI.DrawTexture(new Rect(0, 0, width * .59f, height), shadeLeft);
        }
        else
        {
            if (!shadeTop) shadeTop = Shade(false, true, 205);
            if (!shadeBottom) shadeBottom = Shade(false, false, 255);
            GUI.DrawTexture(new Rect(0, 0, width, height * .37f), shadeTop);
            GUI.DrawTexture(new Rect(0, height * .42f, width, height * .58f), shadeBottom);
        }
        GUI.depth = depth;
    }

    void DrawTitle(float width, float height)
    {
        bool wide = WideMenu;
        float w = wide ? Mathf.Min(424, width * .42f) : Mathf.Min(390, width - 32);
        float x = wide ? Mathf.Max(24, width * .056f) : (width - w) / 2;
        float y = wide ? height * .47f : height - 220;
        float logoWidth = wide ? w : w * .90f;
        float logoHeight = Mathf.Min(height * .32f, logoWidth * .49f);
        float logoX = wide ? x : (width - logoWidth) / 2;
        if (!logo) logo = Resources.Load<Texture2D>("CampusArt/title-logo");
        var mark = new Rect(logoX, wide ? y - logoHeight - 29 : 14, logoWidth, logoHeight);
        if (logo) GUI.DrawTexture(mark, logo, ScaleMode.ScaleToFit, true);
        else CampusUI.Label(mark, "Polytech Tycoon", 31, CampusPalette.Paper, true, TextAnchor.MiddleCenter);

        var pointer = Event.current.mousePosition;
        if (pointer != previousPointer)
        {
            previousPointer = pointer;
            int hovered = Mathf.FloorToInt((pointer.y - y) / 46);
            if (hovered >= 0 && hovered < TitleChoices.Length && TitleEnabled(hovered) &&
                new Rect(x, y + 46 * hovered, w, 42).Contains(pointer)) titleChoice = hovered;
        }

        for (int i = 0; i < TitleChoices.Length; i++)
        {
            var rect = new Rect(x, y, w, 42);
            if (TitleItem(rect, TitleChoices[i], TitleEnabled(i), titleChoice == i)) ActivateTitle(i);
            y += 46;
        }
        if (latestSlot >= 0)
            CampusUI.Label(new Rect(x + 29, y + 1, w - 29, 21), SaveSummary(saves[latestSlot]), 13, CampusUI.Soft);
        if (status.Length > 0) DrawStatus(new Rect(x, y + 24, w, 20));
    }

    static bool TitleItem(Rect rect, string title, bool enabled, bool primary)
    {
        bool pressed = enabled && GUI.Button(rect, GUIContent.none, GUIStyle.none);
        if (primary)
        {
            var rail = new Rect(rect.x, rect.y + 2, rect.width, rect.height - 4);
            CampusUI.Fill(new Rect(rail.x, rail.y + 4, rail.width, rail.height), new Color32(23, 30, 43, 210), 3);
            CampusUI.Fill(rail, CampusPalette.Sun, 3);
            CampusUI.Fill(new Rect(rail.x + 4, rail.y, rail.width - 8, 2), new Color32(255, 230, 151, 255), 0);
            DrawArrow(new Vector2(rail.x + 11, rail.y + 13), CampusPalette.Navy);
        }
        CampusUI.Label(new Rect(rect.x + 29, rect.y, rect.width - 29, rect.height), title, 23,
            primary ? CampusPalette.Navy : enabled ? CampusPalette.Paper : Muted, true);
        return pressed;
    }

    static void DrawArrow(Vector2 p, Color ink)
    {
        CampusUI.Fill(new Rect(p.x, p.y, 3, 12), ink, 0);
        CampusUI.Fill(new Rect(p.x + 3, p.y + 2, 3, 8), ink, 0);
        CampusUI.Fill(new Rect(p.x + 6, p.y + 4, 3, 4), ink, 0);
    }

    static void Plate(Rect rect)
    {
        CampusUI.Fill(new Rect(rect.x, rect.y + 5, rect.width, rect.height), new Color32(13, 19, 26, 190), 12);
        CampusUI.Fill(rect, Panel, 12);
        CampusUI.Fill(new Rect(rect.x + 14, rect.y, rect.width - 28, 2), CampusPalette.Peach, 1);
    }

    void DrawPauseButton(float width, float scale)
    {
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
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
        var rect = new Rect((width-w)/2, (height-353)/2, w, 353);
        Plate(rect);
        GUI.BeginGroup(rect);
        CampusPalette.Tile(new Rect(15, 15, 45, 45), CampusPalette.Sun);
        PauseIcon(new Rect(31, 26, 13, 19), CampusPalette.Navy);
        CampusUI.Label(new Rect(72, 10, w - 88, 34), "Пауза", 27, CampusPalette.Paper, true);
        CampusUI.Label(new Rect(73, 42, w - 89, 20), $"День {CampusClock.DayIndex}   ·   {CampusClock.TimeLabel}", 14, CampusUI.Soft);
        float inner = w - 30;
        if (MenuButton(new Rect(15, 75, inner, 43), "Продолжить", CampusPalette.Sun, CampusPalette.Navy)) SetPause(false);
        if (MenuButton(new Rect(15, 123, inner, 41), "Сохранить игру", CampusPalette.Mint, CampusPalette.Navy))
        {
            CampusSound.Play("tap");
            OpenSlots(Modal.Save);
        }
        if (MenuButton(new Rect(15, 169, inner, 41), "Загрузить игру", Secondary, CampusPalette.Paper))
        {
            CampusSound.Play("tap");
            OpenSlots(Modal.Load);
        }
        if (MenuButton(new Rect(15, 215, inner, 41), "Настройки", Secondary, CampusPalette.Paper)) options.Open();
        if (MenuButton(new Rect(15, 261, inner, 41), "В главное меню", Secondary, CampusPalette.Paper) && SaveProgress(AcademicState.AutosaveSlot))
        {
            CampusSound.Play("tap");
            Reload(false);
        }
        var feedback = new Rect(15, 312, inner, 25);
        if (pausedByFocus && status.Length == 0)
            CampusUI.Label(feedback, "Пауза при смене окна", 13, CampusUI.Soft, false, TextAnchor.MiddleCenter);
        else DrawStatus(feedback);
        GUI.EndGroup();
    }

    void DrawSlots(float width, float height)
    {
        CampusPalette.ModalBackground(width, height);
        bool writing = modal == Modal.Save;
        float w = Mathf.Min(width - 24, 548), h = writing ? 324 : 389;
        var rect = new Rect((width - w) / 2, (height - h) / 2, w, h);
        Plate(rect);
        GUI.BeginGroup(rect);
        CampusPalette.Tile(new Rect(14, 14, 40, 40), writing ? CampusPalette.Mint : CampusPalette.Sun);
        CampusPalette.Icon(new Rect(21, 21, 26, 26), CampusIcon.Calendar);
        CampusUI.Label(new Rect(63, 13, w - 111, 44), writing ? "Сохранить игру" : "Загрузить игру", 24, CampusPalette.Paper, true);
        if (MenuButton(new Rect(w - 43, 16, 29, 32), "×", Secondary, CampusPalette.Paper)) Back();
        float y = 69;
        for (int slot = writing ? 1 : 0; slot < saves.Length; slot++, y += 64)
            DrawSlot(new Rect(14, y, w - 28, 58), slot, writing);
        if (MenuButton(new Rect(14, h - 43, 92, 29), "‹ Назад", Secondary, CampusPalette.Paper, 14)) Back();
        DrawStatus(new Rect(116, h - 45, w - 132, 32));
        GUI.EndGroup();
    }

    void DrawSlot(Rect rect, int slot, bool writing)
    {
        var saved = saves[slot];
        bool enabled = writing || saved != null;
        bool hover = enabled && rect.Contains(Event.current.mousePosition);
        CampusUI.Fill(rect, hover ? new Color32(62, 90, 104, 255) : enabled ? Secondary : Disabled, 4);
        CampusUI.Fill(new Rect(rect.x, rect.y + 6, 3, rect.height - 12),
            enabled ? writing ? CampusPalette.Mint : CampusPalette.Sun : new Color32(97, 112, 121, 255), 0);
        float labelWidth = rect.width - 40;
        CampusUI.Label(new Rect(rect.x + 13, rect.y + 3, labelWidth, 24), SlotName(slot), 16, CampusPalette.Paper, true);
        CampusUI.Label(new Rect(rect.x + 13, rect.y + 26, labelWidth, 24),
            saved == null ? "Свободный слот" : SaveSummary(saved), 13, Muted);
        if (saved != null && rect.width >= 248 && saved.savedUtcTicks > 0 && saved.savedUtcTicks <= DateTime.MaxValue.Ticks)
        {
            string date = new DateTime(saved.savedUtcTicks, DateTimeKind.Utc).ToLocalTime().ToString("dd.MM HH:mm", Russian);
            CampusUI.Label(new Rect(rect.xMax - 145, rect.y + 6, 110, 22), date, 12, Muted, false, TextAnchor.MiddleRight);
        }
        if (enabled)
        {
            DrawArrow(new Vector2(rect.xMax - 20, rect.y + 22), CampusPalette.Paper);
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) ChooseSlot(slot);
        }
    }

    static string SlotName(int slot) => slot == AcademicState.AutosaveSlot ? "Автосохранение" : $"Слот {slot}";

    static string SaveSummary(AcademicState save) =>
        $"День {CampusClock.SavedDay(save)}  ·  Ур. {Mathf.Max(1, save.bestUniversityLevel)}  ·  {save.SavedBalance.ToString("N0", Russian)} ₽";

    void DrawConfirmation(float width, float height)
    {
        CampusPalette.ModalBackground(width, height);
        float w = Mathf.Min(width - 28, 436);
        var rect = new Rect((width-w)/2, (height-208)/2, w, 208);
        Plate(rect);
        GUI.BeginGroup(rect);
        var (heading, detail, action) = modal switch
        {
            Modal.ConfirmNew => ("Начать новую игру?", "Автосохранение будет заменено.", "Начать заново"),
            Modal.ConfirmOverwrite => ($"Перезаписать слот {selectedSlot}?", "Прежний прогресс в слоте будет заменён.", "Перезаписать"),
            _ => ("Загрузить сохранение?", "Игра вернётся к выбранному прогрессу.", "Загрузить")
        };
        CampusUI.Label(new Rect(16, 13, w - 32, 34), heading, 23, CampusPalette.Paper, true);
        CampusUI.Label(new Rect(16, 52, w - 32, 45), detail, 14, CampusUI.Soft);
        if (MenuButton(new Rect(14, 103, w - 28, 39), "Отмена", Secondary, CampusPalette.Paper)) Back();
        if (MenuButton(new Rect(14, 148, w - 28, 39), action, CampusPalette.Peach, CampusPalette.Navy))
        {
            if (modal == Modal.ConfirmNew) Reload(true, guided: chooseGuided);
            else if (modal == Modal.ConfirmOverwrite) SaveSelectedSlot();
            else Reload(true, saves[selectedSlot]);
        }
        DrawStatus(new Rect(14, 187, w - 28, 19));
        GUI.EndGroup();
    }

    void DrawStatus(Rect rect) => CampusUI.Label(rect, status, 13,
        saveFailed ? CampusPalette.Peach : CampusPalette.Mint, false, TextAnchor.MiddleCenter);

    static bool MenuButton(Rect rect, string title, Color fill, Color ink, int size = 17)
        => CampusUI.Button(rect, title, fill, ink, size);
}
