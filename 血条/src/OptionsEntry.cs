using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace SilkHealthBars
{
    // MenuButtonList regenerates controller navigation each time Options opens.
    // Edit its current contents, never restore a stale snapshot over a different mod's button.
    internal sealed class OptionsEntry
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly FieldInfo Entries = typeof(MenuButtonList).GetField("entries", Flags);
        readonly MenuButtonList list;
        readonly MenuButton back;
        readonly RectTransform content;
        readonly VerticalLayoutGroup layout;
        readonly LayoutElement row;
        internal readonly MenuButton Button;
        int count = -1;
        bool registered;

        internal OptionsEntry(MenuScreen options, RectTransform holder, MenuButton button)
        {
            list = options.GetComponent<MenuButtonList>();
            content = (RectTransform)options.transform.Find("Content");
            layout = content.GetComponent<VerticalLayoutGroup>();
            back = options.backButton;
            Button = button;
            row = holder.gameObject.AddComponent<LayoutElement>();
            row.preferredHeight = 0;
        }

        internal void Register()
        {
            row.transform.SetParent(content, false);
            Position();
            Edit(true);
            registered = true;
            if (list.isActiveAndEnabled) list.SetupActive();
        }

        internal void Unregister()
        {
            if (!registered || !list || !Button) return;
            Edit(false);
            registered = false;
            if (list.isActiveAndEnabled) list.SetupActive();
        }

        void Edit(bool insert)
        {
            if (Entries?.GetValue(list) is not Array active) throw new MissingFieldException("MenuButtonList.entries");
            Type type = active.GetType().GetElementType();
            FieldInfo target = type.GetField("selectable", Flags) ?? throw new MissingFieldException("Entry.selectable");
            var items = new List<object>(active.Length + 1);
            int before = -1;
            foreach (object item in active)
            {
                var control = target.GetValue(item) as Selectable;
                if (control == Button) continue;
                if (control == back) before = items.Count;
                items.Add(item);
            }
            if (insert)
            {
                object added = Activator.CreateInstance(type, true);
                target.SetValue(added, Button);
                items.Insert(before < 0 ? items.Count : before, added);
            }
            else if (items.Count == active.Length) return;
            Array result = Array.CreateInstance(type, items.Count);
            for (int i = 0; i < items.Count; i++) result.SetValue(items[i], i);
            Entries.SetValue(list, result);
        }

        internal void Position()
        {
            // Normally seven rows including Abyss Crest fit in the native vertical group.
            // If other mods consume the gap above Back, use the free space to its left.
            if (count == content.childCount) return;
            count = content.childCount;
            float backY = content.InverseTransformPoint(back.transform.position).y;
            var rect = (RectTransform)row.transform;
            float last = layout ? content.rect.yMax - layout.padding.top - (count - 1) * layout.spacing : backY;
            row.ignoreLayout = !layout || last < backY + 105;
            if (row.ignoreLayout)
            {
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                rect.anchoredPosition = new Vector2(-640, backY);
                rect.sizeDelta = new Vector2(600, 0);
                Button.transform.localScale = Vector3.one * .78f;
            }
            else Button.transform.localScale = Vector3.one;
        }
    }
}
