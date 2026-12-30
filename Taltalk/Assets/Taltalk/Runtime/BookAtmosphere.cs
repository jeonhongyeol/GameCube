using Taltalk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    // A foreground layer inside the illustration mask. No independent clock: navigation,
    // reduced motion and pausing apply to weather and confetti as well as the camera.
    internal sealed class BookAtmosphere : MaskableGraphic
    {
        private float time;
        private string scene;
        private BookEffect action;
        private float strength;
        internal StoryPainting Painting;
        private static readonly Color32[] Paper =
        {
            new Color32(251, 135, 95, 205), new Color32(255, 203, 69, 218),
            new Color32(90, 212, 192, 200), new Color32(251, 135, 184, 207)
        };

        internal void Animate(string key, float seconds, BookEffect effect = BookEffect.Twinkle, float intensity = 0)
        {
            scene = key;
            time = seconds;
            action = effect;
            strength = intensity;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (time < .7f || scene == null) return;
            bool rain = scene == "Rain", party = scene == "Birthday";
            var box = rectTransform.rect;
            float unit = box.height;
            if (Painting != null && Painting.Cheer > 0)
            {
                float cheer = Painting.Cheer;
                var head = Rect.NormalizedToPoint(box, Painting.FaceCenter);
                for (int i = 0; i < 5; i++)
                {
                    float angle = Mathf.PI * (.09f + .205f * i);
                    var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    var position = head + direction * unit * (.16f + .106f * cheer);
                    StoryMarker.Glint(mesh, position, unit * .045f * cheer);
                }
            }
            if (Painting != null && Painting.ObjectShine > 0)
            {
                var center = Rect.NormalizedToPoint(box, Painting.ObjectCenter);
                float radius = unit * .10f;
                float size = unit * .04f * Painting.ObjectShine;
                StoryMarker.Glint(mesh, center + new Vector2(-radius, radius * .44f), size);
                StoryMarker.Glint(mesh, center + new Vector2(radius, -.28f * radius), size * .8f);
            }
            if (Painting != null && strength > .02f)
                DrawAction(mesh, Rect.NormalizedToPoint(box, Painting.ObjectCenter), unit);
            int count = rain ? 58 : party ? 23 : 7;
            for (int i = 0; i < count; i++)
            {
                float phase = i * 2.39f;
                float speed = .67f + .31f * Mathf.Sin(phase);
                float drift = time * speed;
                float y = 1 - Mathf.Repeat(phase + drift * (rain ? 1.5f : party ? .22f : .041f), 1);
                float x = Mathf.Repeat(i * .618f + (rain ? .13f * y : .047f * Mathf.Sin(drift + phase)), 1);
                Vector2 point = Rect.NormalizedToPoint(box, new Vector2(x, y));
                if (rain)
                    Strip(mesh, point, new Vector2(.003f, .014f) * unit, .0016f * unit, new Color32(226, 248, 255, 150));
                else if (party)
                    Strip(mesh, point, new Vector2(Mathf.Cos(phase + drift * 6), Mathf.Sin(phase + drift * 6)) *
                        (.009f * unit), .004f * unit, Paper[i % Paper.Length]);
                else
                {
                    float size = (.006f + .005f * Mathf.Sin(phase + time * 2)) * unit;
                    var gold = new Color32(255, 251, 186, 181);
                    Strip(mesh, point, Vector2.up * size, size * .14f, gold);
                    Strip(mesh, point, Vector2.right * size * .76f, size * .14f, gold);
                }
            }
        }

        private void DrawAction(VertexHelper mesh, Vector2 origin, float unit)
        {
            byte alpha = (byte)(175 * strength);
            switch (action)
            {
                case BookEffect.Splash:
                    // Droplets fan out from the narrated object instead of falling over the entire screen.
                    for (int i = 0; i < 7; i++)
                    {
                        float angle = Mathf.PI * (.13f + .125f * i);
                        var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                        var point = origin + direction * unit * (.06f + .115f * strength);
                        Strip(mesh, point, direction * unit * .014f, unit * .0045f, new Color32(201, 246, 255, alpha));
                    }
                    break;
                case BookEffect.Whoosh:
                    for (int i = 0; i < 4; i++)
                    {
                        var point = origin + new Vector2(-.066f - .021f * i, (i - 1.5f) * .033f) * unit;
                        Strip(mesh, point, new Vector2(.026f + .018f * strength, .005f) * unit,
                            unit * .0035f, new Color32(255, 246, 209, alpha));
                    }
                    break;
                default:
                    for (int i = 0; i < 4; i++)
                    {
                        float angle = Mathf.PI * (.13f + .39f * i);
                        var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * unit * (.08f + .077f * strength);
                        StoryMarker.Glint(mesh, origin + offset, unit * (.012f + .022f * strength));
                    }
                    break;
            }
        }

        private static void Strip(VertexHelper mesh, Vector2 point, Vector2 axis, float width, Color32 color)
        {
            int i = mesh.currentVertCount;
            Vector2 edge = new Vector2(-axis.y, axis.x).normalized * width;
            mesh.AddVert(point - axis - edge, color, Vector2.zero);
            mesh.AddVert(point - axis + edge, color, Vector2.zero);
            mesh.AddVert(point + axis + edge, color, Vector2.zero);
            mesh.AddVert(point + axis - edge, color, Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2);
            mesh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
