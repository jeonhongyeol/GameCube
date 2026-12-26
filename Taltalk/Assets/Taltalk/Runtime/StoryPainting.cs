using Taltalk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    // An establishing shot, two detail shots, then a pullback. All movement runs
    // from the narration clock, including the curled edge when a new page opens.
    internal sealed class StoryPainting : RawImage
    {
        private const int Columns = 40, Rows = 24;
        private float turn, time, voice, zoom;
        private Vector2 focus, actor, prop;
        private Vector2 objectPoint;
        private float glint;

        // Only cue concrete objects with a known location, never a guessed position for an abstract verb.
        internal void Highlight(string cue, float strength)
        {
            objectPoint = cue switch
            {
                "BookMorning21" => new Vector2(.39f, .56f),
                "BookMorning51" => new Vector2(.44f, .25f),
                "BookMorning61" => new Vector2(.55f, .52f),
                "BookRain20" => new Vector2(.39f, .8f),
                "BookRain30" => new Vector2(.41f, .12f),
                "BookRain51" => new Vector2(.44f, .26f),
                "BookRain71" => new Vector2(.54f, .82f),
                "BookPark40" => new Vector2(.55f, .32f),
                "BookPark52" => new Vector2(.43f, .24f),
                "BookMarket20" => new Vector2(.54f, .36f),
                "BookMarket32" => new Vector2(.31f, .44f),
                "BookBirthday02" => new Vector2(.25f, .8f),
                "BookBirthday30" => new Vector2(.43f, .43f),
                "BookBirthday71" => new Vector2(.44f, .41f),
                "BookBedtime01" => new Vector2(.68f, .67f),
                "BookBedtime50" => new Vector2(.37f, .39f),
                "BookTrain01" => new Vector2(.29f, .73f),
                "BookTrain22" => new Vector2(.67f, .61f),
                "BookTrain51" => new Vector2(.69f, .57f),
                "BookBeach02" => new Vector2(.59f, .27f),
                "BookBeach62" => new Vector2(.48f, .39f),
                "BookGarden01" => new Vector2(.73f, .34f),
                "BookGarden42" => new Vector2(.69f, .41f),
                "BookLibrary31" => new Vector2(.49f, .39f),
                "BookBaking23" => new Vector2(.44f, .18f),
                "BookCamping51" => new Vector2(.52f, .36f),
                "BookCamping62" => new Vector2(.64f, .8f),
                _ => Vector2.zero
            };
            glint = objectPoint == Vector2.zero ? 0 : strength;
        }

        // Each page has its own camera marks: actor and action (x,y in percent
        // from top left). They double as soft anchors for the moving illustration.
        private static readonly System.Collections.Generic.Dictionary<string, Vector4[]> Shots =
            new System.Collections.Generic.Dictionary<string, Vector4[]>
        {
            ["Morning"] = new[] { Mark(24,32,74,55), Mark(33,36,55,25), Mark(65,35,39,45), Mark(30,43,52,65),
                Mark(60,33,36,19), Mark(43,33,46,75), Mark(22,41,56,47), Mark(73,36,16,44) },
            ["Park"] = new[] { Mark(34,42,14,23), Mark(36,43,58,48), Mark(42,43,49,74), Mark(33,41,61,33),
                Mark(34,38,56,67), Mark(48,42,43,77), Mark(30,45,62,46), Mark(36,44,48,63) },
            ["Rain"] = new[] { Mark(51,57,75,31), Mark(30,33,33,78), Mark(54,59,39,23), Mark(37,28,39,77),
                Mark(36,37,55,79), Mark(60,49,44,72), Mark(31,38,60,66), Mark(35,53,54,20) },
            ["Market"] = new[] { Mark(54,50,26,38), Mark(52,51,73,74), Mark(61,43,52,65), Mark(63,43,31,57),
                Mark(34,46,34,65), Mark(62,43,36,38), Mark(64,46,33,66), Mark(37,43,49,72) },
            ["Birthday"] = new[] { Mark(33,52,25,19), Mark(29,45,47,20), Mark(28,44,38,64), Mark(70,43,43,57),
                Mark(30,36,47,55), Mark(22,41,36,60), Mark(26,39,48,63), Mark(31,43,44,59) },
            ["Bedtime"] = new[] { Mark(35,46,68,33), Mark(30,42,41,71), Mark(38,30,33,59), Mark(62,51,38,69),
                Mark(45,36,43,60), Mark(64,45,37,61), Mark(57,52,43,34), Mark(42,43,76,20) },
            ["Train"] = new[] { Mark(49,59,29,27), Mark(64,46,41,51), Mark(19,56,67,39), Mark(53,37,47,62),
                Mark(57,44,84,35), Mark(23,43,69,43), Mark(37,43,18,36), Mark(34,46,78,27) },
            ["Beach"] = new[] { Mark(66,45,59,73), Mark(31,33,44,79), Mark(34,32,42,68), Mark(31,39,45,67),
                Mark(25,35,45,59), Mark(73,43,49,68), Mark(26,34,48,61), Mark(67,40,46,71) },
            ["Garden"] = new[] { Mark(34,37,73,66), Mark(31,42,36,76), Mark(59,28,45,70), Mark(31,34,45,68),
                Mark(37,42,69,59), Mark(22,51,47,50), Mark(69,45,34,39), Mark(29,42,53,62) },
            ["Library"] = new[] { Mark(64,45,48,14), Mark(72,49,41,40), Mark(36,43,38,72), Mark(65,40,49,61),
                Mark(27,48,49,70), Mark(70,47,49,58), Mark(28,42,47,66), Mark(36,39,44,65) },
            ["Baking"] = new[] { Mark(29,45,42,70), Mark(67,45,40,76), Mark(73,48,40,62), Mark(69,47,41,58),
                Mark(25,36,49,72), Mark(28,41,51,73), Mark(21,52,60,65), Mark(28,39,48,64) },
            ["Camping"] = new[] { Mark(30,47,73,47), Mark(69,38,46,67), Mark(66,43,48,63), Mark(43,48,72,47),
                Mark(34,45,46,62), Mark(32,39,52,64), Mark(38,59,64,20), Mark(38,51,58,38) }
        };

        private static Vector4 Mark(int x, int y, int u, int v) =>
            new Vector4(x, 100 - y, u, 100 - v) * .01f;

        internal void Open(Texture2D art, string book, int page)
        {
            texture = art;
            raycastTarget = false;
            Vector4 shot = Shots[book][page];
            actor = new Vector2(shot.x, shot.y);
            prop = new Vector2(shot.z, shot.w);
            turn = time = voice = zoom = 0;
            glint = 0;
            SetVerticesDirty();
        }

        internal void Animate(int beat, float age, float speech)
        {
            float fraction = Mathf.Clamp01(age / ListeningStory.SecondsPerLine);
            time = (beat + fraction) * ListeningStory.SecondsPerLine;
            turn = 1 - Mathf.SmoothStep(0, 1, time / .7f);
            voice = speech;
            var center = new Vector2(.5f, .5f);
            float travel = Mathf.SmoothStep(0, 1, fraction);
            switch (beat)
            {
                case 0:
                    focus = Vector2.Lerp(center, actor, travel);
                    zoom = .13f * travel;
                    break;
                case 1:
                    focus = actor;
                    zoom = .13f + .15f * travel;
                    break;
                case 2:
                    focus = Vector2.Lerp(actor, prop, travel);
                    zoom = .28f;
                    break;
                default:
                    focus = Vector2.Lerp(prop, center, travel);
                    zoom = .28f * (1 - travel);
                    break;
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (texture == null) return;
            var box = rectTransform.rect;
            float nod = .013f * Mathf.Sin(3.2f * time) + voice * .017f;
            float gesture = .014f * Mathf.Sin(time * 4.2f);
            for (int y = 0; y <= Rows; y++)
            for (int x = 0; x <= Columns; x++)
            {
                var uv = new Vector2(x / (float)Columns, y / (float)Rows);
                Vector2 p = uv + (uv - focus) * zoom;
                float body = Mathf.Clamp01(1 - (uv - actor).sqrMagnitude * 12);
                float action = Mathf.Clamp01(1 - (uv - prop).sqrMagnitude * 20);
                float lockY = Mathf.Clamp01(10 * Mathf.Min(uv.y, 1 - uv.y));
                float lockX = Mathf.Clamp01(10 * Mathf.Min(uv.x, 1 - uv.x));
                p.y += lockY * (body * body * nod + action * action * gesture);
                p.x += lockX * body * body * .007f * Mathf.Sin(time * 2);
                float curl = Mathf.Sin(uv.x * Mathf.PI) * turn;
                p.x = Mathf.Lerp(p.x, .015f * uv.x, turn);
                p.y += curl * .055f * (uv.y - .5f);
                mesh.AddVert(box.min + Vector2.Scale(p, box.size), Color.Lerp(Color.white, Color.gray, curl), uv);
                if (x == 0 || y == 0) continue;
                int i = mesh.currentVertCount - 1, below = i - Columns - 1;
                mesh.AddTriangle(below - 1, i - 1, i);
                mesh.AddTriangle(i, below, below - 1);
            }
        }

        internal Vector2 ObjectCenter => objectPoint + (objectPoint - focus) * zoom;
        internal float ObjectShine => glint;
    }
}
