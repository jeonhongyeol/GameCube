using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        // Figma Forest sheet: two columns, three rows. Sprite.Create uses a bottom-left origin.
        private enum WritingTone { Ivory, Honey, Leaf, Aqua, Rose, Paper }
        private readonly Sprite[] canopy = new Sprite[6];

        private void LoadWritingSkin()
        {
            var sheet = Resources.Load<Texture2D>("Taltalk/Canopy");
            if (sheet == null) return;
            int w = sheet.width / 2, h = sheet.height / 3;
            float scale = w / 512f;
            for (int i = 0; i < canopy.Length; i++)
            {
                var slice = new UnityEngine.Rect(i % 2 * w, (2 - i / 2) * h, w, h);
                var border = new Vector4(76, 81, 76, 73) * scale;
                canopy[i] = Sprite.Create(sheet, slice, new Vector2(.5f, .5f), 323 * scale,
                    0, SpriteMeshType.FullRect, border);
                canopy[i].name = "Canopy " + (WritingTone)i;
            }
        }

        private void ReleaseWritingSkin()
        {
            foreach (var sprite in canopy)
                if (sprite != null) Destroy(sprite);
        }

        private void ShowWritingCompanion()
        {
            stage = ToyStage.Attach(page, sound, renderQuality);
            if (stage != null)
            {
                stage.BuildLandscape("WritingGarden", landscapeMeshes, !ReduceMotion, backdrop.texture != null);
                stage.Companion(WithPanda, !ReduceMotion, .175f, .36f, 1.70f, cheerHeight: .38f);
                if (guideInLesson && checkpoint?.EncounterReached == true && currentRoute != null) stage.ShowChallenger(currentRoute);
                stage.Decorate("WritingGarden", !ReduceMotion);
                return;
            }
            var portrait = CompanionFullPortrait(page, WithPanda, .013f, .055f, .348f, .790f, "Writing companion");
            if (portrait == null)
            {
                ShowStoryPortrait(.01f, .085f, .365f, .788f);
                return;
            }
            stageCompanion = AnimatePortrait(portrait);
        }

        private void ApplyWritingFrame(Image image, WritingTone tone)
        {
            var skin = canopy[(int)tone];
            image.material = null;
            image.sprite = skin != null ? skin : woodFrame;
            image.type = Image.Type.Sliced;
            image.color = skin != null ? Color.white : tone switch
            {
                WritingTone.Leaf => Green,
                WritingTone.Honey => Gold,
                WritingTone.Aqua => Sky,
                WritingTone.Rose => new Color32(255, 171, 142, 255),
                _ => Cream
            };
        }

        private void PaperPanel(RectTransform panel)
        {
            var image = panel.gameObject.AddComponent<Image>();
            ApplyWritingFrame(image, WritingTone.Paper);
            image.raycastTarget = false;
        }

        private Button WritingButton(Transform parent, string caption, float left, float bottom, float right, float top,
            WritingTone tone, UnityAction action, int size, WritingIcon.Kind? icon = null, bool iconOnRight = false)
        {
            // Keep localized names for screen readers and navigation tests.
            bool compact = true;
            switch (caption)
            {
                case "홈": icon = WritingIcon.Kind.Home; break;
                case "뒤로": case "이전": case "이전 쪽": icon = WritingIcon.Kind.Back; break;
                case "다음": case "다음 쪽": icon = WritingIcon.Kind.Next; break;
                case "잠깐 쉬기": icon = WritingIcon.Kind.Pause; break;
                case "다시 듣기": icon = WritingIcon.Kind.Sound; break;
                default: compact = false; break;
            }
            var shell = Rect(parent, caption, left, bottom, right, top);
            if (compact)
            {
                shell.name = caption + " slot";
                shell = Rect(shell, caption, 0, 0, 1, 1);
                var fit = shell.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectRatio = 1.08f;
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            }
            var image = shell.gameObject.AddComponent<Image>();
            ApplyWritingFrame(image, tone);
            Color textColor = tone == WritingTone.Leaf ? new Color32(31, 72, 45, 255) : tone == WritingTone.Aqua
                ? new Color32(19, 71, 93, 255) : new Color32(99, 51, 26, 255);
            var label = Label(shell, caption, size, icon.HasValue && !iconOnRight ? .25f : .09f,
                .16f, icon.HasValue && iconOnRight ? .75f : .92f, .92f, Color.clear);
            label.color = textColor;
            StyleMenuText(label);
            if (compact) label.enabled = false;
            var highlight = label.gameObject.AddComponent<Shadow>();
            highlight.effectColor = new Color32(255, 250, 228, 155);
            highlight.effectDistance = new Vector2(0, -1.6f);
            if (icon.HasValue)
            {
                var slot = compact ? Rect(shell, "Control icon", .17f, .20f, .83f, .88f)
                    : Rect(shell, "Control icon", iconOnRight ? .695f : .095f, .27f, iconOnRight ? .875f : .265f, .81f);
                var symbol = slot.gameObject.AddComponent<WritingIcon>();
                symbol.Symbol = icon.Value;
                symbol.color = textColor;
                symbol.raycastTarget = false;
            }
            var button = shell.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.pressedColor = new Color(.92f, .89f, .84f, 1f);
            button.colors = colors;
            button.onClick.AddListener(action);
            // Photoreal backdrops leave a flat plate. A short contact shadow seats the button.
            var seat = shell.gameObject.AddComponent<Shadow>();
            seat.effectColor = new Color32(22, 11, 5, 242);
            seat.effectDistance = new Vector2(7.2f, -46f);
            var contact = shell.gameObject.AddComponent<Shadow>();
            contact.effectColor = new Color32(12, 6, 3, 250);
            contact.effectDistance = new Vector2(1.4f, -22f);
            var ground = shell.gameObject.AddComponent<Shadow>();
            ground.effectColor = new Color32(32, 16, 7, 196);
            ground.effectDistance = new Vector2(0f, -14f);
            if (!ReduceMotion) shell.gameObject.AddComponent<WoodButtonFeedback>();
            AccessibilityName(button, caption);
            return button;
        }

        private void WritingTitle(string glyph)
        {
            var title = Label(page, glyph, 65, .287f, .833f, .733f, .988f, Color.clear);
            title.fontStyle = FontStyle.Bold;
            title.color = Color.white;
            title.gameObject.AddComponent<WritingTitleColor>().GlyphLength = glyph.Length;
            var outline = title.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(3, -3);
            outline.effectColor = new Color32(123, 66, 36, 255);
            var shadow = title.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(2, -3);
            shadow.effectColor = new Color32(71, 44, 30, 170);
        }

        private Text StoryPrompt(string copy)
        {
            // Long Hangul/math cues wrap inside the bubble. Keep a gap under the pause control.
            var speech = Rect(page, "Companion speech", .023f, .716f, .348f, .840f);
            var surface = speech.gameObject.AddComponent<StorySpeech>();
            var speechSeat = speech.gameObject.AddComponent<Shadow>();
            speechSeat.effectColor = new Color32(42, 24, 12, 204);
            speechSeat.effectDistance = new Vector2(3.2f, -20f);
            var speechContact = speech.gameObject.AddComponent<Shadow>();
            speechContact.effectColor = new Color32(36, 20, 10, 150);
            speechContact.effectDistance = new Vector2(0.8f, -9f);
            var button = speech.gameObject.AddComponent<Button>();
            button.targetGraphic = surface;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => { if (AcceptingAnswer) ReplayActivityInstruction(); });
            AccessibilityName(button, "캐릭터 안내 다시 듣기");
            var speaker = Rect(speech, "Speaker", .028f, .22f, .177f, .78f).gameObject.AddComponent<WritingIcon>();
            speaker.Symbol = WritingIcon.Kind.Sound;
            speaker.color = new Color32(137, 83, 44, 255);
            speaker.raycastTarget = false;
            var text = Label(speech, copy, 28, .171f, .025f, .982f, .975f, Color.clear);
            text.fontStyle = FontStyle.Bold;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 18;
            text.resizeTextMaxSize = 28;
            return text;
        }
    }

    internal sealed class JourneyFrame : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = rectTransform.rect;
            float radius = Mathf.Min(box.width, box.height) * .088f;
            StrokePad.Box(mesh, new Rect(box.x - 8, box.y - 16, box.width + 16, box.height + 14),
                radius + 8, new Color32(53, 36, 25, 48));
            StrokePad.Box(mesh, new Rect(box.x - 4, box.y - 9, box.width + 8, box.height + 8),
                radius + 3, new Color32(62, 42, 26, 78));
            StrokePad.Box(mesh, new Rect(box.x - 2, box.y - 3, box.width + 4, box.height + 5),
                radius + 2, new Color32(169, 114, 62, 255), new Color32(138, 86, 43, 255));
            // Rounded maple lip, honey bevel and a recessed edge against the painting.
            float rim = Mathf.Min(box.width, box.height) * .025f;
            StrokePad.Box(mesh, box, radius, new Color32(255, 221, 148, 255), new Color32(178, 99, 39, 255));
            var inset = new Rect(box.x + rim * .38f, box.y + rim * .38f,
                box.width - rim * .76f, box.height - rim * .76f);
            StrokePad.Box(mesh, inset, radius - rim * .38f, new Color32(137, 72, 32, 255), new Color32(255, 211, 136, 255));
            inset = new Rect(box.x + rim * .76f, box.y + rim * .76f,
                box.width - rim * 1.52f, box.height - rim * 1.52f);
            StrokePad.Box(mesh, inset, radius - rim * .76f, new Color32(99, 55, 27, 255),
                (Color32)Color.Lerp(color, new Color32(156, 92, 41, 255), .64f));
        }
    }

    internal sealed class StorySpeech : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = rectTransform.rect;
            float radius = Mathf.Min(box.height * .32f, box.width * .15f);
            var border = new Color32(188, 124, 66, 255);
            var creamTop = new Color32(255, 253, 240, 255);
            var creamBottom = new Color32(255, 240, 202, 255);
            // Soft drop shadow + warm wooden outer rim + creamy pillow fill + outlined pointer tail.
            StrokePad.Box(mesh, new Rect(box.x - 2, box.y - 7, box.width + 4, box.height + 3),
                radius + 2, new Color32(64, 41, 22, 78));
            float x = box.xMin + box.width * .28f;
            int shadowTip = mesh.currentVertCount;
            mesh.AddVert(new Vector2(x - 3, box.yMin + 1), border, Vector2.zero);
            mesh.AddVert(new Vector2(x + box.width * .16f + 3, box.yMin + 1), border, Vector2.zero);
            mesh.AddVert(new Vector2(x + box.width * .035f, box.yMin - box.height * .26f - 2), border, Vector2.zero);
            mesh.AddTriangle(shadowTip, shadowTip + 1, shadowTip + 2);
            StrokePad.Box(mesh, new Rect(box.x - 2.5f, box.y - 2.5f, box.width + 5f, box.height + 5f),
                radius + 2.5f, new Color32(220, 162, 95, 255), border);
            StrokePad.Box(mesh, box, radius, creamTop, creamBottom);
            StrokePad.Box(mesh, new Rect(box.x + 8, box.yMax - 6, Mathf.Max(0, box.width - 16), 3.5f),
                1.75f, new Color32(255, 255, 255, 195));
            int tip = mesh.currentVertCount;
            mesh.AddVert(new Vector2(x, box.yMin + 3), creamBottom, Vector2.zero);
            mesh.AddVert(new Vector2(x + box.width * .16f, box.yMin + 3), creamBottom, Vector2.zero);
            mesh.AddVert(new Vector2(x + box.width * .035f, box.yMin - box.height * .23f), creamBottom, Vector2.zero);
            mesh.AddTriangle(tip, tip + 1, tip + 2);
        }
    }

    internal sealed class WoodButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private bool pressed, active;
        private float current = 1f;

        public void OnPointerDown(PointerEventData data)
        {
            pressed = true;
            active = true;
        }

        public void OnPointerUp(PointerEventData data) => pressed = false;
        public void OnPointerExit(PointerEventData data) => pressed = false;

        private void LateUpdate()
        {
            if (!active) return;
            float target = pressed ? .935f : 1f;
            float speed = pressed ? 28f : 18f;
            current = Mathf.Lerp(current, target, 1 - Mathf.Exp(-speed * Mathf.Min(Time.unscaledDeltaTime, .05f)));
            if (!pressed && Mathf.Abs(current - 1f) < .002f)
            {
                current = 1f;
                active = false;
            }
            transform.localScale = Vector3.one * current;
        }
    }

    internal sealed class WritingTitleColor : BaseMeshEffect
    {
        internal int GlyphLength;
        internal bool Portal;

        public override void ModifyMesh(VertexHelper mesh)
        {
            var vertex = default(UIVertex);
            for (int i = 0; i + 3 < mesh.currentVertCount; i += 4)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                float top = vertex.position.y;
                mesh.PopulateUIVertex(ref vertex, i + 2);
                float bottom = vertex.position.y;
                float lo = Mathf.Min(top, bottom), hi = Mathf.Max(top, bottom);
                int index = i / 4;
                bool lessonGlyph = index < GlyphLength || Portal && index == 0;
                Color low = lessonGlyph ? new Color32(244, 116, 101, 255) : new Color32(255, 173, 48, 255);
                Color high = lessonGlyph ? new Color32(255, 183, 159, 255) : new Color32(255, 247, 186, 255);
                if (Portal && index == 1)
                {
                    low = new Color32(91, 194, 217, 255);
                    high = new Color32(193, 244, 239, 255);
                }
                for (int j = i; j < i + 4; j++)
                {
                    mesh.PopulateUIVertex(ref vertex, j);
                    vertex.color = Color.Lerp(low, high, Mathf.InverseLerp(lo, hi, vertex.position.y));
                    mesh.SetUIVertex(vertex, j);
                }
            }
        }
    }

    internal sealed class WritingIcon : MaskableGraphic
    {
        internal enum Kind { List, Back, Next, Sound, Play, Pencil, Reset, Book, Number, Star, Home, Pause }
        internal Kind Symbol;
        private Vector2 center;
        private float size;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var box = rectTransform.rect;
            center = box.center;
            size = Mathf.Min(box.width, box.height);
            switch (Symbol)
            {
                case Kind.List:
                    for (int i = -1; i <= 1; i++)
                    {
                        float y = i * .22f;
                        Line(mesh, -.34f, y, -.3f, y, .1f);
                        Line(mesh, -.13f, y, .35f, y, .088f);
                    }
                    break;
                case Kind.Back: Arrow(mesh, -1); break;
                case Kind.Next: Arrow(mesh, 1); break;
                case Kind.Sound:
                    Triangle(mesh, new Vector2(-.03f, -.32f), new Vector2(-.39f, 0), new Vector2(-.03f, .32f));
                    Line(mesh, -.4f, 0, -.061f, 0, .32f);
                    Arc(mesh, .24f, -45, 45, .07f);
                    Arc(mesh, .4f, -48, 48, .07f);
                    break;
                case Kind.Play:
                    Triangle(mesh, new Vector2(-.24f, -.34f), new Vector2(-.24f, .34f), new Vector2(.34f, 0));
                    break;
                case Kind.Pencil:
                    Line(mesh, -.205f, -.22f, .25f, .24f, .20f);
                    Triangle(mesh, new Vector2(-.40f, -.40f), new Vector2(-.21f, -.115f), new Vector2(-.115f, -.22f));
                    break;
                case Kind.Reset:
                    Arc(mesh, .31f, 32, 350, .093f);
                    Triangle(mesh, new Vector2(.36f, .35f), new Vector2(.075f, .17f), new Vector2(.39f, .075f));
                    break;
                case Kind.Book:
                    Line(mesh, 0, -.31f, 0, .25f, .065f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Line(mesh, 0, .23f, side * .31f, .34f, .065f);
                        Line(mesh, side * .31f, .34f, side * .31f, -.18f, .065f);
                        Line(mesh, side * .31f, -.18f, 0, -.30f, .065f);
                    }
                    break;
                case Kind.Number:
                    Line(mesh, -.32f, .12f, -.20f, .24f, .075f);
                    Line(mesh, -.20f, .24f, -.20f, -.25f, .075f);
                    Line(mesh, .06f, .25f, .31f, .25f, .075f);
                    Line(mesh, .31f, .25f, .31f, .09f, .075f);
                    Line(mesh, .31f, .09f, .05f, -.24f, .075f);
                    Line(mesh, .05f, -.24f, .32f, -.24f, .075f);
                    break;
                case Kind.Star:
                    for (int i = 0; i < 10; i++)
                    {
                        float angle = Mathf.PI / 2 + i * Mathf.PI / 5;
                        float next = angle + Mathf.PI / 5;
                        float a = i % 2 == 0 ? .48f : .23f;
                        float b = i % 2 == 0 ? .23f : .48f;
                        Triangle(mesh, Vector2.zero, a * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)),
                            b * new Vector2(Mathf.Cos(next), Mathf.Sin(next)));
                    }
                    break;
                case Kind.Home:
                    // Cozy little roof + house body.
                    Triangle(mesh, new Vector2(-.44f, .02f), new Vector2(0, .44f), new Vector2(.44f, .02f));
                    Line(mesh, -.30f, -.03f, .30f, -.03f, .18f);
                    Line(mesh, -.20f, -.10f, -.20f, -.38f, .20f);
                    Line(mesh, .20f, -.10f, .20f, -.38f, .20f);
                    break;
                case Kind.Pause:
                    Line(mesh, -.18f, -.32f, -.18f, .32f, .18f);
                    Line(mesh, .18f, -.32f, .18f, .32f, .18f);
                    break;
            }
        }

        private void Arrow(VertexHelper mesh, int direction)
        {
            Line(mesh, -.36f * direction, 0, .29f * direction, 0, .09f);
            Line(mesh, .05f * direction, .22f, .29f * direction, 0, .09f);
            Line(mesh, .05f * direction, -.22f, .29f * direction, 0, .09f);
        }

        private void Arc(VertexHelper mesh, float radius, float from, float to, float width)
        {
            Vector2 last = new Vector2(Mathf.Cos(from * Mathf.Deg2Rad), Mathf.Sin(from * Mathf.Deg2Rad)) * radius;
            for (int i = 1; i <= 16; i++)
            {
                float angle = Mathf.Lerp(from, to, i / 16f) * Mathf.Deg2Rad;
                var point = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                Line(mesh, last.x, last.y, point.x, point.y, width);
                last = point;
            }
        }

        private void Line(VertexHelper mesh, float x, float y, float toX, float toY, float width)
        {
            var a = new Vector2(x, y);
            var b = new Vector2(toX, toY);
            var side = Vector2.Perpendicular(b - a).normalized * width / 2;
            Triangle(mesh, a - side, a + side, b + side);
            Triangle(mesh, a - side, b + side, b - side);
        }

        private void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c)
        {
            int index = mesh.currentVertCount;
            mesh.AddVert(center + a * size, color, Vector2.zero);
            mesh.AddVert(center + b * size, color, Vector2.zero);
            mesh.AddVert(center + c * size, color, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
        }
    }
}
