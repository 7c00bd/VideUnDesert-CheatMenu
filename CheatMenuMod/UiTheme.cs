using System.Collections.Generic;
using UnityEngine;

namespace VideUnDesertCheatMenu
{
    public enum MenuThemePreset
    {
        Amber,
        Cyan,
        Emerald,
        Violet,
        Crimson
    }

    public sealed class UiTheme
    {
        public MenuThemePreset Preset { get; private set; } = MenuThemePreset.Amber;

        public Color Accent { get; private set; }
        public Color AccentSoft { get; private set; }
        public Color BgWindow { get; private set; } = new Color(0.062f, 0.068f, 0.088f, 0.97f);
        public Color BgSidebar { get; private set; } = new Color(0.045f, 0.050f, 0.066f, 0.99f);
        public Color BgCard { get; private set; } = new Color(0.088f, 0.098f, 0.125f, 0.98f);
        public Color BgHeader { get; private set; } = new Color(0.052f, 0.058f, 0.076f, 0.99f);
        public Color BorderSoft { get; private set; } = new Color(0.145f, 0.165f, 0.215f, 1f);
        public Color TextPrimary { get; private set; } = new Color(0.93f, 0.94f, 0.97f, 1f);
        public Color TextMuted { get; private set; } = new Color(0.56f, 0.61f, 0.70f, 1f);
        public Color Success { get; private set; } = new Color(0.18f, 0.62f, 0.40f, 1f);
        public Color Danger { get; private set; } = new Color(0.68f, 0.21f, 0.24f, 1f);

        public GUIStyle WindowStyle { get; private set; }
        public GUIStyle SidebarStyle { get; private set; }
        public GUIStyle CardStyle { get; private set; }
        public GUIStyle HeaderStyle { get; private set; }
        public GUIStyle FooterStyle { get; private set; }
        public GUIStyle DividerStyle { get; private set; }
        public GUIStyle TitleStyle { get; private set; }
        public GUIStyle BadgeStyle { get; private set; }
        public GUIStyle SectionTitleStyle { get; private set; }
        public GUIStyle LabelStyle { get; private set; }
        public GUIStyle MutedLabelStyle { get; private set; }
        public GUIStyle StatPillStyle { get; private set; }
        public GUIStyle ButtonStyle { get; private set; }
        public GUIStyle AccentButtonStyle { get; private set; }
        public GUIStyle DangerButtonStyle { get; private set; }
        public GUIStyle CloseButtonStyle { get; private set; }
        public GUIStyle TabButtonStyle { get; private set; }
        public GUIStyle TabActiveStyle { get; private set; }
        public GUIStyle TextFieldStyle { get; private set; }
        public GUIStyle SliderStyle { get; private set; }
        public GUIStyle SliderThumbStyle { get; private set; }
        public GUIStyle ScrollbarStyle { get; private set; }
        public GUIStyle ScrollbarThumbStyle { get; private set; }
        public GUIStyle ProgressBgStyle { get; private set; }
        public GUIStyle ProgressFillStyle { get; private set; }
        public GUIStyle MiniHudStyle { get; private set; }

        private Texture2D switchOnTrack;
        private Texture2D switchOffTrack;
        private Texture2D switchKnob;

        private readonly List<Texture2D> createdTextures = new List<Texture2D>();
        private bool initialized;

        public void SetPreset(MenuThemePreset preset)
        {
            if (Preset == preset && initialized) return;
            Preset = preset;
            initialized = false;
        }

        public void EnsureInitialized()
        {
            if (initialized) return;
            ClearTextures();

            switch (Preset)
            {
                case MenuThemePreset.Cyan:
                    Accent = new Color(0.22f, 0.76f, 0.90f, 1f);
                    AccentSoft = new Color(0.12f, 0.42f, 0.54f, 1f);
                    break;
                case MenuThemePreset.Emerald:
                    Accent = new Color(0.22f, 0.76f, 0.48f, 1f);
                    AccentSoft = new Color(0.12f, 0.44f, 0.28f, 1f);
                    break;
                case MenuThemePreset.Violet:
                    Accent = new Color(0.62f, 0.45f, 0.94f, 1f);
                    AccentSoft = new Color(0.36f, 0.24f, 0.58f, 1f);
                    break;
                case MenuThemePreset.Crimson:
                    Accent = new Color(0.88f, 0.32f, 0.38f, 1f);
                    AccentSoft = new Color(0.50f, 0.16f, 0.20f, 1f);
                    break;
                default:
                    Accent = new Color(0.90f, 0.66f, 0.28f, 1f);
                    AccentSoft = new Color(0.52f, 0.36f, 0.12f, 1f);
                    break;
            }

            var winTex = MakeRoundedTex(24, 24, 8f, BgWindow, BorderSoft);
            var sideTex = MakeSolidTex(BgSidebar);
            var cardTex = MakeRoundedTex(24, 24, 6f, BgCard, BorderSoft);
            var headerTex = MakeSolidTex(BgHeader);
            var dividerTex = MakeSolidTex(BorderSoft);
            var pillTex = MakeRoundedTex(20, 20, 5f, new Color(0.11f, 0.125f, 0.162f, 1f), BorderSoft);

            var btnNormal = MakeRoundedTex(20, 20, 5f, new Color(0.135f, 0.150f, 0.195f, 1f), new Color(0.19f, 0.215f, 0.28f, 1f));
            var btnHover = MakeRoundedTex(20, 20, 5f, new Color(0.18f, 0.20f, 0.26f, 1f), new Color(0.28f, 0.32f, 0.42f, 1f));
            var btnActive = MakeRoundedTex(20, 20, 5f, AccentSoft, Accent);

            var accNormal = MakeRoundedTex(20, 20, 5f, AccentSoft, Accent);
            var accHover = MakeRoundedTex(20, 20, 5f, new Color(Accent.r * 0.80f, Accent.g * 0.80f, Accent.b * 0.80f, 1f), Accent);

            var dngNormal = MakeRoundedTex(20, 20, 5f, new Color(0.32f, 0.11f, 0.13f, 1f), Danger);
            var dngHover = MakeRoundedTex(20, 20, 5f, Danger, new Color(0.86f, 0.36f, 0.38f, 1f));

            var tabNormal = MakeSolidTex(Color.clear);
            var tabHover = MakeRoundedTex(20, 20, 5f, new Color(0.095f, 0.110f, 0.145f, 1f), Color.clear);
            var tabActive = MakeTabActiveTex(new Color(0.11f, 0.128f, 0.172f, 1f), Accent);

            var fieldBg = MakeRoundedTex(20, 20, 5f, new Color(0.052f, 0.058f, 0.078f, 1f), BorderSoft);
            var fieldFocus = MakeRoundedTex(20, 20, 5f, new Color(0.062f, 0.070f, 0.095f, 1f), Accent);

            var sliderBg = MakeRoundedTex(12, 6, 3f, new Color(0.16f, 0.18f, 0.24f, 1f), Color.clear);
            var thumbTex = MakeCircleTex(14, Accent, new Color(1f, 1f, 1f, 0.35f));

            var scrollTrack = MakeRoundedTex(10, 10, 3f, new Color(0.05f, 0.055f, 0.072f, 0.7f), Color.clear);
            var scrollThumb = MakeRoundedTex(10, 16, 3f, new Color(0.24f, 0.27f, 0.35f, 0.9f), Color.clear);

            var progBg = MakeRoundedTex(20, 20, 5f, new Color(0.052f, 0.058f, 0.078f, 1f), BorderSoft);
            var progFill = MakeRoundedTex(16, 16, 4f, Accent, Color.clear);
            var miniBg = MakeRoundedTex(24, 24, 6f, new Color(0.055f, 0.062f, 0.082f, 0.86f), BorderSoft);

            switchOnTrack = MakeRoundedTex(38, 20, 10f, Success, Color.clear);
            switchOffTrack = MakeRoundedTex(38, 20, 10f, new Color(0.17f, 0.19f, 0.25f, 1f), BorderSoft);
            switchKnob = MakeCircleTex(16, Color.white, new Color(0f, 0f, 0f, 0.2f));

            WindowStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(0, 0, 0, 0),
                border = new RectOffset(8, 8, 8, 8)
            };
            WindowStyle.normal.background = winTex;

            SidebarStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(8, 8, 10, 10),
                margin = new RectOffset(0, 0, 0, 0)
            };
            SidebarStyle.normal.background = sideTex;

            CardStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(12, 12, 10, 10),
                margin = new RectOffset(0, 0, 0, 8),
                border = new RectOffset(6, 6, 6, 6)
            };
            CardStyle.normal.background = cardTex;

            HeaderStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(14, 12, 8, 8),
                margin = new RectOffset(0, 0, 0, 0)
            };
            HeaderStyle.normal.background = headerTex;

            FooterStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(14, 14, 6, 6),
                margin = new RectOffset(0, 0, 0, 0)
            };
            FooterStyle.normal.background = headerTex;

            DividerStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0),
                fixedHeight = 1f
            };
            DividerStyle.normal.background = dividerTex;

            TitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                margin = new RectOffset(0, 6, 0, 0)
            };
            TitleStyle.normal.textColor = TextPrimary;

            BadgeStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(7, 7, 2, 2),
                alignment = TextAnchor.MiddleCenter,
                border = new RectOffset(5, 5, 5, 5)
            };
            BadgeStyle.normal.background = pillTex;
            BadgeStyle.normal.textColor = Accent;

            SectionTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                margin = new RectOffset(0, 0, 0, 6)
            };
            SectionTitleStyle.normal.textColor = Accent;

            LabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                wordWrap = true,
                alignment = TextAnchor.MiddleLeft
            };
            LabelStyle.normal.textColor = TextPrimary;

            MutedLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                wordWrap = true,
                alignment = TextAnchor.MiddleLeft
            };
            MutedLabelStyle.normal.textColor = TextMuted;

            StatPillStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 11,
                padding = new RectOffset(9, 9, 4, 4),
                margin = new RectOffset(0, 6, 0, 0),
                alignment = TextAnchor.MiddleCenter,
                border = new RectOffset(5, 5, 5, 5)
            };
            StatPillStyle.normal.background = pillTex;
            StatPillStyle.normal.textColor = TextPrimary;

            ButtonStyle = MakeBtnStyle(btnNormal, btnHover, btnActive, TextPrimary, TextAnchor.MiddleCenter, 12);
            AccentButtonStyle = MakeBtnStyle(accNormal, accHover, accNormal, Color.white, TextAnchor.MiddleCenter, 12, true);
            DangerButtonStyle = MakeBtnStyle(dngNormal, dngHover, dngNormal, Color.white, TextAnchor.MiddleCenter, 12, true);
            CloseButtonStyle = MakeBtnStyle(btnNormal, dngHover, dngNormal, TextMuted, TextAnchor.MiddleCenter, 12, true);

            TabButtonStyle = MakeBtnStyle(tabNormal, tabHover, tabActive, TextMuted, TextAnchor.MiddleLeft, 12);
            TabButtonStyle.padding = new RectOffset(12, 8, 6, 6);
            TabButtonStyle.fixedHeight = 30f;

            TabActiveStyle = MakeBtnStyle(tabActive, tabActive, tabActive, TextPrimary, TextAnchor.MiddleLeft, 12, true);
            TabActiveStyle.padding = new RectOffset(12, 8, 6, 6);
            TabActiveStyle.fixedHeight = 30f;
            TabActiveStyle.border = new RectOffset(6, 5, 5, 5);

            TextFieldStyle = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 12,
                padding = new RectOffset(9, 9, 5, 5),
                border = new RectOffset(5, 5, 5, 5),
                alignment = TextAnchor.MiddleLeft,
                fixedHeight = 27f
            };
            TextFieldStyle.normal.background = fieldBg;
            TextFieldStyle.normal.textColor = TextPrimary;
            TextFieldStyle.focused.background = fieldFocus;
            TextFieldStyle.focused.textColor = Color.white;

            SliderStyle = new GUIStyle(GUI.skin.horizontalSlider)
            {
                fixedHeight = 5,
                margin = new RectOffset(2, 2, 9, 9),
                border = new RectOffset(3, 3, 2, 2)
            };
            SliderStyle.normal.background = sliderBg;

            SliderThumbStyle = new GUIStyle(GUI.skin.horizontalSliderThumb)
            {
                fixedWidth = 14,
                fixedHeight = 14
            };
            SliderThumbStyle.normal.background = thumbTex;

            ScrollbarStyle = new GUIStyle(GUI.skin.verticalScrollbar)
            {
                fixedWidth = 7f,
                margin = new RectOffset(2, 2, 0, 0)
            };
            ScrollbarStyle.normal.background = scrollTrack;

            ScrollbarThumbStyle = new GUIStyle(GUI.skin.verticalScrollbarThumb)
            {
                fixedWidth = 7f,
                border = new RectOffset(3, 3, 4, 4)
            };
            ScrollbarThumbStyle.normal.background = scrollThumb;

            ProgressBgStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(0, 0, 0, 0),
                border = new RectOffset(5, 5, 5, 5)
            };
            ProgressBgStyle.normal.background = progBg;

            ProgressFillStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(0, 0, 0, 0),
                border = new RectOffset(4, 4, 4, 4)
            };
            ProgressFillStyle.normal.background = progFill;

            MiniHudStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(12, 12, 8, 8),
                border = new RectOffset(6, 6, 6, 6)
            };
            MiniHudStyle.normal.background = miniBg;

            initialized = true;
        }

        public void Dispose()
        {
            ClearTextures();
            initialized = false;
        }

        private void ClearTextures()
        {
            for (int i = 0; i < createdTextures.Count; i++)
            {
                if (createdTextures[i] != null) Object.Destroy(createdTextures[i]);
            }
            createdTextures.Clear();
        }

        private Texture2D MakeSolidTex(Color col)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixel(0, 0, col);
            tex.Apply();
            createdTextures.Add(tex);
            return tex;
        }

        private Texture2D MakeRoundedTex(int w, int h, float radius, Color fill, Color border)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            float halfW = w * 0.5f;
            float halfH = h * 0.5f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float px = Mathf.Abs((x + 0.5f) - halfW) - (halfW - radius);
                    float py = Mathf.Abs((y + 0.5f) - halfH) - (halfH - radius);
                    float dist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f))
                                 + Mathf.Min(Mathf.Max(px, py), 0f) - radius;

                    if (dist > 0.75f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (border.a > 0.01f && dist > -1.0f)
                    {
                        float alpha = Mathf.Clamp01(0.75f - dist);
                        tex.SetPixel(x, y, new Color(border.r, border.g, border.b, border.a * alpha));
                    }
                    else
                    {
                        float alpha = Mathf.Clamp01(0.75f - dist);
                        tex.SetPixel(x, y, new Color(fill.r, fill.g, fill.b, fill.a * alpha));
                    }
                }
            }
            tex.Apply();
            createdTextures.Add(tex);
            return tex;
        }

        private Texture2D MakeTabActiveTex(Color fill, Color stripe)
        {
            const int w = 24;
            const int h = 24;
            var tex = MakeRoundedTex(w, h, 5f, fill, Color.clear);
            for (int y = 4; y < h - 4; y++)
            {
                for (int x = 0; x < 3; x++)
                {
                    tex.SetPixel(x, y, stripe);
                }
            }
            tex.Apply();
            return tex;
        }

        private Texture2D MakeCircleTex(int size, Color fill, Color outline)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float c = size * 0.5f;
            float r = c - 1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) - c;
                    float dy = (y + 0.5f) - c;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - r;
                    if (dist > 0.7f) tex.SetPixel(x, y, Color.clear);
                    else if (outline.a > 0.01f && dist > -0.9f)
                        tex.SetPixel(x, y, new Color(outline.r, outline.g, outline.b, outline.a * Mathf.Clamp01(0.7f - dist)));
                    else
                        tex.SetPixel(x, y, new Color(fill.r, fill.g, fill.b, fill.a * Mathf.Clamp01(0.7f - dist)));
                }
            }
            tex.Apply();
            createdTextures.Add(tex);
            return tex;
        }

        private static GUIStyle MakeBtnStyle(
            Texture2D normal,
            Texture2D hover,
            Texture2D active,
            Color textColor,
            TextAnchor align,
            int fontSize,
            bool bold = false)
        {
            var s = new GUIStyle(GUI.skin.button)
            {
                fontSize = fontSize,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                alignment = align,
                padding = new RectOffset(10, 10, 5, 5),
                margin = new RectOffset(2, 2, 2, 2),
                border = new RectOffset(5, 5, 5, 5),
                fixedHeight = 27f
            };
            s.normal.background = normal;
            s.normal.textColor = textColor;
            s.hover.background = hover;
            s.hover.textColor = Color.white;
            s.active.background = active;
            s.active.textColor = Color.white;
            return s;
        }

        public void BeginCard(string title = null)
        {
            GUILayout.BeginVertical(CardStyle);
            if (!string.IsNullOrEmpty(title))
            {
                GUILayout.Label(title, SectionTitleStyle);
            }
        }

        public void EndCard() => GUILayout.EndVertical();

        public void DrawDivider() => GUILayout.Box(GUIContent.none, DividerStyle, GUILayout.ExpandWidth(true));

        public bool ToggleRow(string label, ref bool value, string hint = null)
        {
            bool changed = false;
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical();
            GUILayout.Label(label, LabelStyle);
            if (!string.IsNullOrEmpty(hint)) GUILayout.Label(hint, MutedLabelStyle);
            GUILayout.EndVertical();
            GUILayout.FlexibleSpace();

            Rect swRect = GUILayoutUtility.GetRect(38f, 20f, GUILayout.Width(38f), GUILayout.Height(20f));
            GUI.DrawTexture(swRect, value ? switchOnTrack : switchOffTrack);
            float knobX = value ? swRect.x + 20f : swRect.x + 2f;
            GUI.DrawTexture(new Rect(knobX, swRect.y + 2f, 16f, 16f), switchKnob);

            if (GUI.Button(swRect, GUIContent.none, GUIStyle.none))
            {
                value = !value;
                changed = true;
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(3f);
            return changed;
        }

        public float SliderRow(string label, float value, float min, float max, string format = "0.0")
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, LabelStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label(value.ToString(format), SectionTitleStyle);
            GUILayout.EndHorizontal();
            return GUILayout.HorizontalSlider(value, min, max, SliderStyle, SliderThumbStyle);
        }

        public void ProgressBar(float ratio, string overlayText)
        {
            ratio = Mathf.Clamp01(ratio);
            Rect rect = GUILayoutUtility.GetRect(10f, 22f, GUILayout.ExpandWidth(true));
            GUI.Box(rect, GUIContent.none, ProgressBgStyle);
            if (ratio > 0.001f)
            {
                Rect fill = new Rect(rect.x + 2f, rect.y + 2f, (rect.width - 4f) * ratio, rect.height - 4f);
                GUI.Box(fill, GUIContent.none, ProgressFillStyle);
            }
            var centered = new GUIStyle(LabelStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 11
            };
            GUI.Label(rect, overlayText, centered);
        }
    }
}
