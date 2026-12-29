using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private enum WritingTone { Ivory, Honey, Leaf, Aqua }
        private Sprite writingFrame;
        private Material honeyFrame, leafFrame, aquaFrame;

        private void LoadWritingSkin()
        {
            var texture = Resources.Load<Texture2D>("Taltalk/WritingFrame");
            if (texture != null)
            {
                writingFrame = Sprite.Create(texture, new UnityEngine.Rect(0, 0, texture.width, texture.height),
                    new Vector2(.5f, .5f), 470, 0, SpriteMeshType.FullRect, new Vector4(109, 109, 109, 109));
            }

            var shader = Resources.Load<Shader>("Taltalk/WritingWood");
            if (shader == null || !shader.isSupported) return;
            honeyFrame = new Material(shader);
            honeyFrame.SetColor("_FaceTint", new Color(1, .878f, .68f));
            leafFrame = new Material(shader);
            leafFrame.SetColor("_FaceTint", new Color(.81f, 1, .78f));
            aquaFrame = new Material(shader);
            aquaFrame.SetColor("_FaceTint", new Color(.64f, .91f, 1));
        }

        private void ReleaseWritingSkin()
        {
            if (writingFrame != null) Destroy(writingFrame);
            if (honeyFrame != null) Destroy(honeyFrame);
            if (leafFrame != null) Destroy(leafFrame);
            if (aquaFrame != null) Destroy(aquaFrame);
        }

        private void ShowWritingCompanion()
        {
            stage = ToyStage.Attach(page, sound, renderQuality);
            if (stage != null)
            {
                stage.BuildLandscape("WritingGarden", landscapeMeshes, !ReduceMotion);
                stage.Companion(WithPanda, !ReduceMotion, .174f, .402f, 2.06f);
                if (guideInLesson && checkpoint?.EncounterReached == true) stage.ShowChallenger(ChallengerVariant);
                stage.Decorate("WritingGarden", !ReduceMotion);
                return;
            }
            var portrait = Resources.Load<Texture2D>("Taltalk/" + (WithPanda ? "PandaWritingPortrait" : "MoriWritingPortrait"));
            if (portrait == null)
            {
                ShowStoryPortrait(.01f, .085f, .365f, .788f);
                return;
            }

            var character = Rect(page, "Writing companion", .013f, .035f, .359f, .805f);
            var image = character.gameObject.AddComponent<FittedArtwork>();
            image.texture = portrait;
            image.VerticalAlignment = 0;
            image.raycastTarget = false;
            stageCompanion = AnimatePortrait(character);
        }

        private void ApplyWritingFrame(Image image, WritingTone tone)
        {
            if (writingFrame == null)
            {
                ApplyWoodSurface(image, tone == WritingTone.Leaf ? Green : tone == WritingTone.Honey ? Gold : tone == WritingTone.Aqua ? Sky : Cream);
                return;
            }

            image.sprite = writingFrame;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            if (tone == WritingTone.Leaf)
            {
                if (leafFrame != null) image.material = leafFrame;
                else image.color = Green;
            }
            if (tone == WritingTone.Honey)
            {
                if (honeyFrame != null) image.material = honeyFrame;
                else image.color = Gold;
            }
            if (tone == WritingTone.Aqua)
            {
                if (aquaFrame != null) image.material = aquaFrame;
                else image.color = Sky;
            }
        }

        private Button WritingButton(Transform parent, string caption, float left, float bottom, float right, float top,
            WritingTone tone, UnityAction action, int size, WritingIcon.Kind? icon = null, bool iconOnRight = false)
        {
            var shell = Rect(parent, caption, left, bottom, right, top);
            var image = shell.gameObject.AddComponent<Image>();
            ApplyWritingFrame(image, tone);
            Color textColor = tone == WritingTone.Leaf ? new Color32(48, 89, 50, 255) : tone == WritingTone.Aqua
                ? new Color32(35, 83, 103, 255) : new Color32(129, 75, 37, 255);
            var label = Label(shell, caption, size, icon.HasValue && !iconOnRight ? .235f : .095f,
                .15f, icon.HasValue && iconOnRight ? .76f : .92f, .92f, Color.clear);
            label.color = textColor;
            label.fontStyle = FontStyle.Bold;
            if (icon.HasValue)
            {
                var slot = Rect(shell, "Control icon", iconOnRight ? .695f : .106f, .276f, iconOnRight ? .87f : .28f, .812f);
                var symbol = slot.gameObject.AddComponent<WritingIcon>();
                symbol.Symbol = icon.Value;
                symbol.color = textColor;
                symbol.raycastTarget = false;
            }
            var button = shell.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            AccessibilityName(button, caption);
            return button;
        }

        private void WritingTitle(string glyph)
        {
            var title = Label(page, glyph + " 따라 써 봐!", 65, .287f, .833f, .733f, .988f, Color.clear);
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
            var speech = Rect(page, "Companion speech", .029f, .748f, .279f, .832f);
            var surface = speech.gameObject.AddComponent<StorySpeech>();
            var button = speech.gameObject.AddComponent<Button>();
            button.targetGraphic = surface;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => { if (AcceptingAnswer) ReplayActivityInstruction(); });
            AccessibilityName(button, "캐릭터 안내 다시 듣기");
            var speaker = Rect(speech, "Speaker", .028f, .22f, .177f, .78f).gameObject.AddComponent<WritingIcon>();
            speaker.Symbol = WritingIcon.Kind.Sound;
            speaker.color = new Color32(137, 83, 44, 255);
            speaker.raycastTarget = false;
            var text = Label(speech, copy, 25, .171f, .025f, .982f, .975f, Color.clear);
            text.fontStyle = FontStyle.Bold;
            return text;
        }
    }

    internal sealed class JourneyFrame : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = rectTransform.rect;
            float radius = Mathf.Min(box.width, box.height) * .086f;
            StrokePad.Box(mesh, new Rect(box.x - 5, box.y - 11, box.width + 10, box.height + 10),
                radius + 5, new Color32(53, 39, 33, 27));
            StrokePad.Box(mesh, new Rect(box.x - 2, box.y - 6, box.width + 4, box.height + 5),
                radius + 1, new Color32(55, 43, 34, 45));
            StrokePad.Box(mesh, box, radius, color);
        }
    }

    internal sealed class StorySpeech : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect box = rectTransform.rect;
            float radius = Mathf.Min(box.height * .28f, box.width * .14f);
            var cream = new Color32(255, 246, 217, 255);
            StrokePad.Box(mesh, new Rect(box.x, box.y - 5, box.width, box.height + 1),
                radius, new Color32(64, 43, 27, 65));
            StrokePad.Box(mesh, box, radius, new Color32(255, 253, 235, 255), cream);
            float x = box.xMin + box.width * .30f;
            int tip = mesh.currentVertCount;
            mesh.AddVert(new Vector2(x, box.yMin + 3), cream, Vector2.zero);
            mesh.AddVert(new Vector2(x + box.width * .17f, box.yMin + 3), cream, Vector2.zero);
            mesh.AddVert(new Vector2(x + box.width * .035f, box.yMin - box.height * .23f), cream, Vector2.zero);
            mesh.AddTriangle(tip, tip + 1, tip + 2);
        }
    }

    internal sealed class WritingStatusPlate : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect panel = rectTransform.rect;
            float radius = Mathf.Min(24, panel.height * .27f);
            StrokePad.Box(mesh, new Rect(panel.x - 2, panel.y - 5, panel.width + 4, panel.height + 2), radius + 2,
                new Color32(91, 86, 69, 33));
            StrokePad.Box(mesh, panel, radius, new Color32(255, 253, 235, 255), new Color32(251, 240, 210, 255));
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
                bool lessonGlyph = index < GlyphLength || Portal && index < 4;
                Color low = lessonGlyph ? new Color32(244, 116, 101, 255) : new Color32(254, 190, 68, 255);
                Color high = lessonGlyph ? new Color32(255, 183, 159, 255) : new Color32(255, 231, 153, 255);
                if (Portal && index >= 8)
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
        internal enum Kind { List, Back, Next, Sound, Play, Pencil, Reset, Book, Number, Star }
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
