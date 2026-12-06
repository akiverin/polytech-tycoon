using System;
using System.Globalization;
using System.Text;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

internal sealed partial class AcademicState
{
    internal const int SaveNameLimit = 32;

    internal static string NormalizeSaveName(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var clean = new StringBuilder(value.Length);
        foreach (char symbol in value)
        {
            if (char.IsWhiteSpace(symbol)) clean.Append(' ');
            else if (!char.IsControl(symbol)) clean.Append(symbol);
        }
        var name = clean.ToString().Trim();
        if (name.Length <= SaveNameLimit) return name.Length == 0 ? null : name;
        int length = char.IsHighSurrogate(name[SaveNameLimit - 1]) ? SaveNameLimit - 1 : SaveNameLimit;
        return name.Substring(0, length).TrimEnd();
    }
}

internal sealed partial class CampusSession
{
    const string SaveNameField = "CampusSaveName";
    static readonly GUIContent saveNameMeasure = new GUIContent();
    static GUIStyle saveMeasureStyle;
    string saveNameDraft;
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void CampusSaveNameShow(float x, float y, float width, float height,
        float screenWidth, float screenHeight, int limit, string value, int pointerOnly);
    [DllImport("__Internal")] static extern string CampusSaveNameRead();
    [DllImport("__Internal")] static extern int CampusSaveNameAction();
    [DllImport("__Internal")] static extern void CampusSaveNameHide();
    bool webSaveNameOpen, restoreSaveKeyboardCapture;
    Rect webSaveNameBounds;
    Vector2Int webSaveNameScreen;
#else
    bool focusSaveName;
    GUIStyle saveNameStyle;
    TouchScreenKeyboard saveNameKeyboard;
#endif

    void BeginSaveName()
    {
        saveNameDraft = saves[selectedSlot]?.saveName ?? "";
#if !UNITY_WEBGL || UNITY_EDITOR
        focusSaveName = true;
#endif
        modal = Modal.NameSave;
    }

    void UpdateSaveName()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        int action = webSaveNameOpen ? CampusSaveNameAction() : 0;
#else
        if (saveNameKeyboard != null)
        {
            var keyboard = saveNameKeyboard;
            if (keyboard.status == TouchScreenKeyboard.Status.Visible)
            {
                saveNameDraft = keyboard.text;
                return;
            }
            saveNameKeyboard = null;
            if (keyboard.status == TouchScreenKeyboard.Status.Done)
            {
                saveNameDraft = keyboard.text;
                SaveSelectedSlot();
            }
            return;
        }
        if (!string.IsNullOrEmpty(Input.compositionString)) return;
        const int action = 0;
#endif
        if (action == 2 || Input.GetKeyDown(KeyCode.Escape)) Back();
        else if (action == 1 || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            SaveSelectedSlot();
    }

    string ReadSaveName()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (webSaveNameOpen) saveNameDraft = CampusSaveNameRead() ?? saveNameDraft;
#endif
        return saveNameDraft;
    }

    void CloseSaveNameInput()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (webSaveNameOpen)
        {
            CampusSaveNameHide();
            WebGLInput.captureAllKeyboardInput = restoreSaveKeyboardCapture;
            webSaveNameOpen = false;
        }
#else
        if (saveNameKeyboard != null) saveNameKeyboard.active = false;
        saveNameKeyboard = null;
#endif
        saveNameDraft = null;
    }

    void DrawSaveName(float width, float height)
    {
        CampusPalette.ModalBackground(width, height);
        float w = Mathf.Min(width - 28, 456);
        var rect = new Rect((width - w) * .5f, (height - 235) * .5f, w, 235);
        Plate(rect);
        bool overwrite = saves[selectedSlot] != null;
        GUI.BeginGroup(rect);
        CampusPalette.Icon(new Rect(15, 13, 30, 30), CampusIcon.Calendar);
        CampusUI.Label(new Rect(52, 9, w - 68, 34), overwrite ? $"Перезаписать слот {selectedSlot}" : $"Сохранить в слот {selectedSlot}",
            w < 348 ? 17 : 22, CampusPalette.Paper, true);
        if (overwrite)
        {
            var hint = new Rect(16, 49, w - 32, 24);
            string warning = saves[selectedSlot].saveName == null
                ? "Прежнее сохранение будет заменено."
                : $"Будет заменено «{saves[selectedSlot].saveName}».";
            CampusUI.Label(hint, FitSaveName(warning, hint.width, 13), 13, Muted);
        }
        CampusUI.Label(new Rect(16, 77, w - 32, 22), "Название сохранения", 14, CampusPalette.Paper, true);
        DrawSaveNameField(new Rect(16, 102, w - 32, 43));
        float half = (w - 40) * .5f;
        bool cancel = MenuButton(new Rect(16, 162, half, 39), "Отмена", Secondary, CampusPalette.Paper, 15);
        bool submit = MenuButton(new Rect(24 + half, 162, half, 39), overwrite ? "Перезаписать" : "Сохранить",
            overwrite ? CampusPalette.Peach : CampusPalette.Mint, CampusPalette.Navy, 15);
        DrawStatus(new Rect(16, 201, w - 32, 27));
        GUI.EndGroup();
        if (cancel) Back();
        else if (submit) SaveSelectedSlot();
    }

    void DrawSaveNameField(Rect field)
    {
        CampusUI.Fill(field, CampusPalette.Paper, 6);
#if UNITY_WEBGL && !UNITY_EDITOR
        if (Event.current.type != EventType.Repaint) return;
        var first = GUIUtility.GUIToScreenPoint(field.min);
        var last = GUIUtility.GUIToScreenPoint(field.max);
        var bounds = Rect.MinMaxRect(first.x, first.y, last.x, last.y);
        var screen = new Vector2Int(Screen.width, Screen.height);
        if (webSaveNameOpen && bounds == webSaveNameBounds && screen == webSaveNameScreen) return;
        if (!webSaveNameOpen)
        {
            restoreSaveKeyboardCapture = WebGLInput.captureAllKeyboardInput;
            WebGLInput.captureAllKeyboardInput = false;
        }
        CampusSaveNameShow(bounds.x, bounds.y, bounds.width, bounds.height, screen.x, screen.y,
            AcademicState.SaveNameLimit, webSaveNameOpen ? null : saveNameDraft, Input.touchSupported ? 1 : 0);
        webSaveNameOpen = true;
        webSaveNameBounds = bounds;
        webSaveNameScreen = screen;
#else
        if (Input.touchSupported && TouchScreenKeyboard.isSupported)
        {
            bool pressed = GUI.Button(field, GUIContent.none, GUIStyle.none);
            bool empty = string.IsNullOrEmpty(saveNameDraft);
            var label = new Rect(field.x + 10, field.y, field.width - 20, field.height);
            CampusUI.Label(label, empty ? "Без имени" : FitSaveName(saveNameDraft, label.width, 16), 16,
                empty ? CampusPalette.Quiet : CampusPalette.Navy);
            if (pressed && saveNameKeyboard == null)
                saveNameKeyboard = TouchScreenKeyboard.Open(saveNameDraft, TouchScreenKeyboardType.Default,
                    autocorrection: false, multiline: false, secure: false, alert: false,
                    textPlaceholder: "Без имени", characterLimit: AcademicState.SaveNameLimit);
            return;
        }
        if (saveNameStyle == null)
        {
            saveNameStyle = new GUIStyle(GUI.skin.textField)
                { font = CampusWorld.Typeface, fontSize = 16, padding = new RectOffset(10, 10, 10, 8) };
            saveNameStyle.normal.background = saveNameStyle.hover.background = saveNameStyle.focused.background = null;
            saveNameStyle.normal.textColor = saveNameStyle.focused.textColor = CampusPalette.Navy;
        }
        GUI.SetNextControlName(SaveNameField);
        saveNameDraft = GUI.TextField(field, saveNameDraft, AcademicState.SaveNameLimit, saveNameStyle);
        if (focusSaveName && Event.current.type == EventType.Repaint)
        {
            GUI.FocusControl(SaveNameField);
            focusSaveName = false;
        }
#endif
    }

    void DrawSlotCaption(Rect rect, int slot)
    {
        var saved = saves[slot];
        bool named = !string.IsNullOrEmpty(saved?.saveName);
        float nameWidth = rect.width - (named ? 112 : 40);
        var name = named ? saved.saveName : SlotName(slot);
        CampusUI.Label(new Rect(rect.x + 13, rect.y + 3, nameWidth, 24), FitSaveName(name, nameWidth, 16, true),
            16, CampusPalette.Paper, true);
        if (named)
            CampusUI.Label(new Rect(rect.xMax - 99, rect.y + 4, 66, 23), SlotName(slot), 12,
                Muted, false, TextAnchor.MiddleRight);
        bool dated = saved != null && rect.width >= 318 && saved.savedUtcTicks > 0 && saved.savedUtcTicks <= DateTime.MaxValue.Ticks;
        float summaryWidth = rect.width - (dated ? 129 : 40);
        var summary = saved == null ? "Свободный слот" : SaveSummary(saved);
        CampusUI.Label(new Rect(rect.x + 13, rect.y + 26, summaryWidth, 24),
            FitSaveName(summary, summaryWidth, 13), 13, Muted);
        if (dated)
        {
            string date = new DateTime(saved.savedUtcTicks, DateTimeKind.Utc).ToLocalTime().ToString("dd.MM HH:mm", Russian);
            CampusUI.Label(new Rect(rect.xMax - 123, rect.y + 27, 90, 22), date, 12,
                Muted, false, TextAnchor.MiddleRight);
        }
    }

    string SaveSlotTitle(int slot) => string.IsNullOrEmpty(saves[slot]?.saveName)
        ? SlotName(slot) : $"«{saves[slot].saveName}»  ·  {SlotName(slot)}";

    void DrawLatestSave(Rect rect)
    {
        var saved = saves[latestSlot];
        if (!string.IsNullOrEmpty(saved.saveName))
        {
            CampusUI.Label(rect, FitSaveName(saved.saveName, rect.width, 13, true), 13, CampusPalette.Soft, true);
            rect.y += 15;
        }
        CampusUI.Label(rect, FitSaveName(SaveSummary(saved), rect.width, 12), 12, Muted);
    }

    static string FitSaveName(string value, float width, int size, bool bold = false)
    {
        saveMeasureStyle ??= new GUIStyle
            { font = CampusWorld.Typeface, padding = new RectOffset(0, 0, 0, 0) };
        saveMeasureStyle.fontSize = size;
        saveMeasureStyle.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        saveNameMeasure.text = value;
        if (saveMeasureStyle.CalcSize(saveNameMeasure).x <= width) return value;
        int[] starts = StringInfo.ParseCombiningCharacters(value);
        int start = 0, end = starts.Length;
        while (end - start > 1)
        {
            int middle = (start + end) / 2;
            saveNameMeasure.text = value.Substring(0, starts[middle]) + "…";
            if (saveMeasureStyle.CalcSize(saveNameMeasure).x <= width) start = middle;
            else end = middle;
        }
        return starts.Length == 0 ? "" : value.Substring(0, starts[start]) + "…";
    }
}
