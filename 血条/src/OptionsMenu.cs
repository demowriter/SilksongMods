using System;
using System.Collections;
using GlobalEnums;
using TeamCherry.Localization;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SilkHealthBars
{
    internal sealed class OptionsMenu : IDisposable
    {
        readonly Plugin host;
        readonly UIManager ui;
        readonly Options settings;
        readonly Action save;
        readonly MenuScreen options;
        readonly OptionRow[] rows = new OptionRow[Options.Count];
        MenuScreen page;
        RectTransform root, holder;
        OptionsEntry entry;
        Text title, entryLabel, backLabel, hint, fontSource;
        bool busy, changed, zh, disposed;
        LanguageCode language;
        Setting selected;

        internal Font HudFont => fontSource && fontSource.font && fontSource.font.dynamic ? fontSource.font : null;

        internal OptionsMenu(Plugin host, UIManager ui, Options settings, Action save)
        {
            this.host = host;
            this.ui = ui;
            this.settings = settings;
            this.save = save;
            options = ui.optionsMenuScreen;
        }

        static RectTransform Rect(string name, Transform parent, float width, float height, float y = 0)
        {
            var obj = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            var r = (RectTransform)obj.transform;
            r.SetParent(parent, false);
            r.sizeDelta = new Vector2(width, height);
            r.anchoredPosition = new Vector2(0, y);
            return r;
        }

        static Text CopyLabel(Text source, Transform parent)
        {
            var text = Object.Instantiate(source, parent, false);
            // The cloned text belongs to this mod. Keep the game's font and alignment helpers.
            foreach (var auto in text.GetComponentsInChildren<AutoLocalizeTextUI>(true))
            {
                auto.enabled = false;
                Object.Destroy(auto);
            }
            text.raycastTarget = false;
            return text;
        }

        static void SetLabel(Text label, string value)
        {
            label.text = value;
            var align = label.GetComponent<FixVerticalAlign>();
            if (align) align.AlignText();
        }

        static MenuButton Button(string name, MenuButton reference, RectTransform parent,
                                 UnityAction click, out Text label)
        {
            var size = ((RectTransform)reference.transform).sizeDelta;
            var rect = Rect(name, parent, size.x, size.y);
            var button = rect.gameObject.AddComponent<MenuButton>();
            var sample = reference.transform.Find("Menu Button Text").GetComponent<Text>();
            label = CopyLabel(sample, rect);
            label.raycastTarget = true;
            button.leftCursor = label.transform.Find("CursorLeft").GetComponent<Animator>();
            button.rightCursor = label.transform.Find("CursorRight").GetComponent<Animator>();
            button.flashEffect = label.transform.Find("FlashEffect").GetComponent<Animator>();
            button.cancelAction = reference.cancelAction;
            button.OnSubmitPressed = new UnityEvent();
            button.OnSubmitPressed.AddListener(click);
            return button;
        }

        internal void Build()
        {
            var native = (RectTransform)options.transform;
            var button = native.Find("Content/GameOptions/GameOptionsButton").GetComponent<MenuButton>();
            var choice = ui.gameOptionsMenuScreen.transform.Find("Content/CamShakeSetting/CamShakePopupOption")
                .GetComponent<MenuOptionHorizontal>();
            var sample = choice.transform.Find("Menu Option Label").GetComponent<Text>();
            fontSource = choice.descriptionText ? choice.descriptionText.GetComponent<Text>() : sample;

            root = Rect("SilkHealthBarsMenu", native.parent, 0, 0);
            root.gameObject.SetActive(false);
            root.anchorMin = native.anchorMin;
            root.anchorMax = native.anchorMax;
            root.pivot = native.pivot;
            root.sizeDelta = native.sizeDelta;
            root.anchoredPosition = native.anchoredPosition;
            root.localScale = native.localScale;
            root.gameObject.AddComponent<CanvasGroup>().alpha = 0;
            page = root.gameObject.AddComponent<MenuScreen>();
            title = CopyLabel(native.Find("Title").GetComponent<Text>(), root);
            if (options.topFleur) page.topFleur = Object.Instantiate(options.topFleur, root, false);
            var note = Rect("Description", root, 1750, 90, -427);
            hint = note.gameObject.AddComponent<Text>();
            hint.font = fontSource.font;
            hint.fontSize = 36;
            hint.alignment = TextAnchor.MiddleCenter;
            hint.color = new Color(.83f, .87f, .90f);
            hint.raycastTarget = false;

            var navigation = new MenuSelectable[rows.Length + 1];
            for (int i = 0; i < rows.Length; ++i)
            {
                var key = (Setting)i;
                var rect = Rect("Health" + key, root, 1220, 70, 345 - i * 82);
                // Include the two animated arrows in the mouse target, even before selection.
                var hit = Rect("Click area", rect, 1510, 78);
                hit.gameObject.AddComponent<Image>().color = Color.clear;
                var row = rows[i] = rect.gameObject.AddComponent<OptionRow>();
                navigation[i] = row;
                row.Label = CopyLabel(sample, rect);
                row.Value = CopyLabel(choice.optionText, rect);
                row.Value.rectTransform.sizeDelta = new Vector2(408, 0);
                row.Value.rectTransform.anchoredPosition = new Vector2(-204, 0);
                row.Value.alignment = TextAnchor.MiddleRight;
                row.Value.resizeTextForBestFit = true;
                row.Value.resizeTextMinSize = 28;
                row.Value.resizeTextMaxSize = choice.optionText.fontSize;
                row.leftCursor = Object.Instantiate(choice.leftCursor, rect, false);
                row.rightCursor = Object.Instantiate(choice.rightCursor, rect, false);
                row.Change = delta =>
                {
                    if (busy || disposed) return;
                    settings.Change(key, delta);
                    changed = true;
                    RefreshValues();
                };
                row.OnSelected += _ => { selected = key; hint.text = Options.Hint(key, zh); };
            }

            var back = Button("Back", options.backButton, root, Close, out backLabel);
            ((RectTransform)back.transform).anchoredPosition = new Vector2(0, -565);
            page.backButton = back;
            page.defaultHighlight = rows[0];
            navigation[rows.Length] = back;
            for (int i = 0; i < navigation.Length; i++)
            {
                var control = navigation[i];
                control.cancelAction = CancelAction.DoNothing;
                control.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = navigation[(i + navigation.Length - 1) % navigation.Length],
                    selectOnDown = navigation[(i + 1) % navigation.Length]
                };
                var trigger = control.gameObject.AddComponent<EventTrigger>();
                var cancel = new EventTrigger.Entry { eventID = EventTriggerType.Cancel };
                cancel.callback.AddListener(_ => Close());
                trigger.triggers.Add(cancel);
            }

            holder = Rect("SilkHealthBars", root, 0, 0);
            var open = Button("HealthBarsOptions", button, holder, Open, out entryLabel);
            open.cancelAction = CancelAction.LeaveOptionsMenu;
            entry = new OptionsEntry(options, holder, open);
            Localize();
            entry.Register();
        }

        void Localize()
        {
            language = Language.CurrentLanguage();
            zh = BossNames.Chinese(language);
            SetLabel(entryLabel, zh ? "怪物血条" : "Enemy Health Bars");
            SetLabel(title, entryLabel.text);
            SetLabel(backLabel, zh ? "返回" : "Back");
            hint.text = Options.Hint(selected, zh);
            for (int i = 0; i < rows.Length; i++) SetLabel(rows[i].Label, Options.Label((Setting)i, zh));
            RefreshValues();
        }

        void RefreshValues()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                SetLabel(rows[i].Value, settings.Format((Setting)i, zh));
                bool duration = i == 2 || i == 4 || i == 6;
                bool dim = duration && settings[(Setting)(i - 1)] != (int)Mode.AfterHit;
                if (i == 4 && settings[Setting.EliteMode] == (int)Mode.Always) dim = false;
                rows[i].Label.color = dim ? new Color(.75f, .75f, .75f) : Color.white;
            }
        }

        bool InOptions => ui && ui.optionsMenuScreen == options && ui.menuState == MainMenuState.OPTIONS_MENU &&
            (ui.uiState == UIState.MAIN_MENU_HOME || ui.uiState == UIState.PAUSED || ui.uiState == UIState.OPTIONS) &&
            (!ui.pauseMenuScreen || !ui.pauseMenuScreen.isActiveAndEnabled);

        internal void Tick()
        {
            if (!entry.Button || !page) return;
            if (entry.Button.isActiveAndEnabled) entry.Position();
            if (!entry.Button.isActiveAndEnabled && !page.isActiveAndEnabled) return;
            if (language != Language.CurrentLanguage()) Localize();
            if (page.isActiveAndEnabled && !busy && (!InOptions || options.isActiveAndEnabled))
            {
                Flush();
                page.gameObject.SetActive(false);
            }
        }

        void Open()
        {
            if (busy || !InOptions || disposed) return;
            Localize();
            host.StartCoroutine(Navigate(options, page, rows[0]));
        }

        void Close()
        {
            if (busy || disposed || !page.isActiveAndEnabled) return;
            Flush();
            host.StartCoroutine(Navigate(page, options, entry.Button));
        }

        IEnumerator Navigate(MenuScreen from, MenuScreen to, Selectable focus)
        {
            busy = true;
            try
            {
                if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
                yield return ui.HideMenu(from, true);
                if (disposed || !InOptions || !to) yield break;
                var group = to.ScreenCanvasGroup;
                group.interactable = group.blocksRaycasts = true;
                yield return ui.ShowMenu(to);
                if (disposed || !InOptions || !to || !to.isActiveAndEnabled) yield break;
                group.interactable = group.blocksRaycasts = true;
                if (focus && focus.isActiveAndEnabled && EventSystem.current) focus.Select();
            }
            finally { busy = false; }
        }

        void Flush()
        {
            if (!changed) return;
            changed = false;
            save();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Flush();
            entry?.Unregister();
            if (holder) Object.Destroy(holder.gameObject);
            if (root) Object.Destroy(root.gameObject);
        }
    }
}
