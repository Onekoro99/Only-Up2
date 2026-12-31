using System.IO;
using UnityEditor;
using UnityEngine;

namespace GirlsFall.Workshop.Editor
{
    // 足場と設備の見た目。上面の高さは当たり判定と同じにする。
    public static partial class WorkshopBuild
    {
        const string Kit = Folder + "/Models/WorkshopKit.fbx#";
        const string Kit3 = "Assets/GirlsFall/S1_SweetArchitecture/Prefabs/";
        const string Art = "Assets/GirlsFall/Areas/CandyKingdom/VisualPilot/Prefabs/";
        const float Ceiling = 42.3f;
        static readonly float[] BeamZ = { -272f, -262f, -250.5f, -238.3f }, BeamX = { -258f, -247f, -240f, -229f };

        static void Materials()
        {
            Directory.CreateDirectory(Folder + "/Materials");
            Make("Glow", new Color(1f, .55f, .16f), .1f, 0f, new Color(1f, .42f, .08f) * 1.6f, false);
            Make("Metal", new Color(.78f, .78f, .82f), .6f, .7f, Color.black, false);
            Make("Leaf", new Color(.42f, .68f, .34f), .15f, 0f, Color.black, false);
            Make("Glass", new Color(1f, .88f, .93f, .32f), .85f, 0f, Color.black, true);
        }
        static void Make(string key, Color color, float smooth, float metal, Color glow, bool clear)
        {
            string path = Folder + "/Materials/WS_" + key + ".mat"; if (AssetDatabase.LoadAssetAtPath<Material>(path)) return;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color, enableInstancing = true };
            m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            if (glow != Color.black) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", glow); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
            if (clear)
            {
                m.SetFloat("_Surface", 1); m.SetInt("_SrcBlend", 5); m.SetInt("_DstBlend", 10); m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000;
            }
            AssetDatabase.CreateAsset(m, path);
        }

        static void PadSkin(Pad p)
        {
            var s = new Skin(); var c = p.Center; float w = p.x1 - p.x0, d = p.z1 - p.z0, h = p.th;
            var mid = c - Vector3.up * h / 2; var size = new Vector3(w, h, d);
            switch (p.kind)
            {
                case "cookie": Cookie(s, p); Ropes(s, p); break;
                case "chandelier":
                    s.Disc(c, p.r, .28f, "Cream", .1f, 40).Disc(c - Vector3.up * .26f, p.r - .15f, h - .26f, "Berry", .1f, 40);
                    for (int i = 0; i < 12; i++) { var o = Around(i, 12, p.r - .1f); s.Disc(c + o - Vector3.up * .32f, .2f, .36f, i % 2 == 0 ? "Pink" : "Mint", .12f, 10); }
                    Ropes(s, p); break;
                case "cakestand":
                    s.Disc(c, p.r, .3f, "White", .12f, 44).Disc(c - Vector3.up * .28f, p.r - .2f, .42f, "Berry", .1f, 44);
                    for (int i = 0; i < 26; i++) s.Disc(c + Around(i, 26, p.r - .12f) - Vector3.up * .1f, .42f, .4f, "White", .15f, 10);
                    s.Lathe(new Vector3(c.x, 0, c.z), new[] { new Vector2(0, 0), new Vector2(2.6f, 0), new Vector2(2.6f, .5f), new Vector2(1.1f, 1.6f), new Vector2(.8f, 9f), new Vector2(1f, 18f), new Vector2(3.2f, 20.35f), new Vector2(0, 20.35f) }, "Cream", 28);
                    break;
                case "plate":
                    s.Disc(c, p.r, h, "Berry", .12f, 28); s.Box(new Vector3(-220.4f, c.y - h - .1f, c.z), new Vector3(2.4f, .25f, .5f), "Chocolate"); break;
                case "beam":
                    s.Box(mid, size, "Chocolate", .08f);
                    bool along = w > d; float len = along ? w : d;
                    for (float k = -len / 2 + .5f; k <= len / 2 - .4f; k += (len - 1f) / 2) s.Box(mid + (along ? Vector3.right : Vector3.forward) * k, along ? new Vector3(.3f, h - .02f, d + .1f) : new Vector3(w + .1f, h - .02f, .3f), "Biscuit", .05f);
                    Ropes(s, p); break;
                case "crate": Crate(s, p); break;
                case "drawer":
                    s.Box(c - Vector3.up * .1f, new Vector3(w, .2f, d), "Biscuit", .05f).Box(mid - Vector3.up * .08f, new Vector3(w - .12f, h - .16f, d - .12f), "Mint", .08f);
                    s.Box(new Vector3(p.x1 - .02f, mid.y, c.z), new Vector3(.12f, h - .5f, d - .6f), "Cream", .05f).Disc(new Vector3(p.x1 + .1f, mid.y + .1f, c.z), .22f, .2f, "Biscuit", .08f, 14); break;
                case "table":
                    s.Box(c - Vector3.up * .15f, new Vector3(w, .3f, d), "Biscuit", .06f).Box(c - Vector3.up * .45f, new Vector3(w - .3f, .32f, d - .3f), "Chocolate", .06f);
                    Edge(s, p, true, true, true, true); break;
                case "cake": s.Model(Kit3 + "ShortcakeStep.prefab", c - Vector3.up * h, Quaternion.identity, new Vector3(w, h, d)); break;
                case "tray":
                    s.Box(c - Vector3.up * .1f, new Vector3(w, .2f, d), "Biscuit", .05f).Box(c - Vector3.up * .28f, new Vector3(w - .16f, .24f, d - .16f), "Chocolate", .05f);
                    Brackets(s, p); break;
                case "cabinet":
                    s.Box(c - Vector3.up * .1f, new Vector3(w, .2f, d), "Biscuit", .05f).Box(mid - Vector3.up * .1f, new Vector3(w - .14f, h - .2f, d - .14f), "Chocolate", .06f);
                    int doors = Mathf.Max(2, Mathf.RoundToInt(w / 1.7f)); float dw = (w - .3f) / doors;
                    for (int i = 0; i < doors; i++) for (int row = 0; row < 2; row++) foreach (int side in new[] { -1, 1 })
                    {
                        float x = p.x0 + .15f + dw * (i + .5f), y = p.top - .66f - row * .84f, z = c.z + side * (d / 2 - .05f);
                        s.Box(new Vector3(x, y, z), new Vector3(dw - .1f, .74f, .14f), row == 0 ? "Mint" : "Cream", .04f).Box(new Vector3(x, y, z + side * .1f), new Vector3(.24f, .24f, .14f), "Biscuit", .06f);
                    }
                    Edge(s, p, p.id == "Cabinet_1", false, true, true);
                    if (p.x1 > -220f) Brackets(s, p); else Ropes(s, p); break;
                case "candybox":
                    s.Box(mid - Vector3.up * .06f, new Vector3(w - .1f, h - .12f, d - .1f), "Berry", .1f).Box(c - Vector3.up * .11f, new Vector3(w, .22f, d), "White", .06f);
                    s.Box(mid - Vector3.up * .05f, new Vector3(.28f, h - .1f, d - .04f), "Pink", .04f); Ropes(s, p); break;
                case "sack":
                    int n = Mathf.RoundToInt(h / 1.6f);
                    for (int i = 0; i < n; i++)
                    {
                        float y = c.y - .8f - i * 1.6f; s.Box(new Vector3(c.x, y, c.z), new Vector3(w, 1.6f, d), "Cream", .22f);
                        s.Box(new Vector3(c.x, y, c.z), new Vector3(w + .04f, .5f, d + .04f), "Berry", .2f);
                    }
                    break;
                case "oven": s.Model(Kit + "Oven", new Vector3(c.x, p.top - h, c.z), Quaternion.identity); break;
                case "awning":
                    for (int i = 0; i < 6; i++) s.Box(new Vector3(p.x0 + (i + .5f) * w / 6, mid.y, c.z), new Vector3(w / 6 + .002f, h, d), i % 2 == 0 ? "Berry" : "White", .03f);
                    Edge(s, p, true, false, true, true); Brackets(s, p); break;
                case "planter":
                    s.Box(c - Vector3.up * .1f, new Vector3(w, .2f, d), "Biscuit", .05f).Box(mid - Vector3.up * .1f, new Vector3(w - .14f, h - .2f, d - .14f), "Berry", .08f);
                    for (int i = 0; i < 4; i++) s.Model(Kit + "Flower", new Vector3(p.x1 - .3f, c.y - .05f, p.z0 + .5f + i * .7f), Quaternion.Euler(0, i * 70, 0), null, 1.2f);
                    Brackets(s, p); break;
                case "floor":
                    s.Box(c - Vector3.up * .14f, new Vector3(w, .28f, d), "Wafer", .025f).Box(c - Vector3.up * .44f, new Vector3(w - .1f, .32f, d - .1f), "Chocolate", .05f);
                    if (p.id == "Floor_West") { FrillLine(s, new Vector3(p.x1, p.top - .1f, -267f), new Vector3(p.x1, p.top - .1f, p.z1), Vector3.right); FrillLine(s, new Vector3(p.x0, p.top - .1f, p.z1), new Vector3(p.x1, p.top - .1f, p.z1), Vector3.forward); }
                    else FrillLine(s, new Vector3(p.x0, p.top - .1f, p.z1), new Vector3(p.x1, p.top - .1f, p.z1), Vector3.forward);
                    break;
                case "path":
                    s.Box(c - Vector3.up * .14f, new Vector3(w, .28f, d), "Wafer", .01f).Box(c - Vector3.up * .38f, new Vector3(w - .14f, .22f, d - .02f), "Chocolate", .01f); break;
                default: // gallery / balcony / sill / wafer
                    s.Box(c - Vector3.up * .14f, new Vector3(w, .28f, d), "Wafer", .04f).Box(c - Vector3.up * (.27f + (h - .28f) / 2), new Vector3(w - .14f, h - .28f, d - .14f), "Chocolate", .05f);
                    Edge(s, p, p.x0 > -265.5f, p.x1 < -220f && Mathf.Abs(p.x1 + 266.3f) > .2f, p.z0 > -279f && Mathf.Abs(p.z0 + 228.8f) > .2f, p.z1 < -229.5f || p.z1 > -227f);
                    Brackets(s, p); break;
            }
            s.Emit(p.id, visual);
        }
        static Vector3 Around(int i, int n, float r) { float a = i * Mathf.PI * 2 / n; return new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); }

        static void Cookie(Skin s, Pad p)
        {
            s.Disc(p.Center, p.r, p.th, "Biscuit", .16f, 36);
            int n = Mathf.RoundToInt(p.r * 7);
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.4f, q = Mathf.Sqrt((i + .6f) / n) * (p.r - .3f);
                s.Disc(p.Center + new Vector3(Mathf.Cos(a) * q, .025f, Mathf.Sin(a) * q), .11f + .03f * (i % 3), .09f, "Chocolate", .04f, 8);
            }
        }
        static void Crate(Skin s, Pad p)
        {
            var c = p.Center; float w = p.x1 - p.x0, d = p.z1 - p.z0, h = p.th, y0 = p.top - h;
            s.Box(c - Vector3.up * .09f, new Vector3(w, .18f, d), "Biscuit", .04f).Box(new Vector3(c.x, y0 + (h - .18f) / 2, c.z), new Vector3(w - .16f, h - .18f, d - .16f), "Biscuit", .03f);
            foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 })
                s.Box(new Vector3(c.x + i * (w / 2 - .14f), y0 + (h - .18f) / 2, c.z + j * (d / 2 - .14f)), new Vector3(.26f, h - .18f, .26f), "Chocolate", .05f);
            for (float y = y0 + .14f; y < p.top - .3f; y += Mathf.Max(.7f, (h - .5f) / 2))
            {
                foreach (int j in new[] { -1, 1 })
                {
                    s.Box(new Vector3(c.x, y, c.z + j * (d / 2 - .1f)), new Vector3(w - .3f, .22f, .16f), "Chocolate", .04f);
                    s.Box(new Vector3(c.x + j * (w / 2 - .1f), y, c.z), new Vector3(.16f, .22f, d - .3f), "Chocolate", .04f);
                }
            }
        }
        static void FrillLine(Skin s, Vector3 a, Vector3 b, Vector3 outward)
        {
            float len = Vector3.Distance(a, b); int n = Mathf.Max(1, Mathf.RoundToInt(len)); var q = Quaternion.LookRotation(outward);
            for (int i = 0; i < n; i++) s.Model(Kit + "Frill", Vector3.Lerp(a, b, (i + .5f) / n) + outward * .02f, q, null, 1f);
        }
        static void Edge(Skin s, Pad p, bool x0, bool x1, bool z0, bool z1)
        {
            float y = p.top - .1f;
            if (x0) FrillLine(s, new Vector3(p.x0, y, p.z0), new Vector3(p.x0, y, p.z1), Vector3.left);
            if (x1) FrillLine(s, new Vector3(p.x1, y, p.z0), new Vector3(p.x1, y, p.z1), Vector3.right);
            if (z0) FrillLine(s, new Vector3(p.x0, y, p.z0), new Vector3(p.x1, y, p.z0), Vector3.back);
            if (z1) FrillLine(s, new Vector3(p.x0, y, p.z1), new Vector3(p.x1, y, p.z1), Vector3.forward);
        }
        // 壁に接した足場を斜めの腕木で支える。
        static void Brackets(Skin s, Pad p)
        {
            Vector3 wall, dir; float reach;
            if (p.x1 >= -219.5f && p.x1 < -219f) { wall = new Vector3(-219.4f, 0, 0); dir = Vector3.left; reach = p.x1 - p.x0; }
            else if (p.x0 > -219f && p.x0 < -218f) { wall = new Vector3(-218.7f, 0, 0); dir = Vector3.right; reach = p.x1 - p.x0; }
            else if (Mathf.Abs(p.x0 + 265.8f) < .3f) { wall = new Vector3(-265.7f, 0, 0); dir = Vector3.right; reach = p.x1 - p.x0; }
            else if (p.x1 < -266f) { wall = new Vector3(-266.3f, 0, 0); dir = Vector3.left; reach = -266.3f - p.x0; }
            else if (Mathf.Abs(p.z1 + 229.3f) < .1f) { wall = new Vector3(0, 0, -229.3f); dir = Vector3.back; reach = p.z1 - p.z0; }
            else if (p.z0 > -229f) { wall = new Vector3(0, 0, -228.7f); dir = Vector3.forward; reach = p.z1 + 228.7f; }
            else { if (p.kind == "tray" && p.id != "Lookout") return; Ropes(s, p); return; }
            bool alongZ = Mathf.Abs(dir.x) > .5f; reach = Mathf.Min(reach * .75f, 3f); float under = p.top - p.th;
            foreach (float k in new[] { .12f, .88f })
            {
                float t = alongZ ? Mathf.Lerp(p.z0, p.z1, k) : Mathf.Lerp(p.x0, p.x1, k); var foot = alongZ ? new Vector3(wall.x, 0, t) : new Vector3(t, 0, wall.z);
                var a = foot + Vector3.up * (under - reach * .8f) + dir * .1f; var b = foot + Vector3.up * (under - .08f) + dir * reach;
                s.Box((a + b) / 2, new Vector3(.24f, .24f, Vector3.Distance(a, b)), "Chocolate", .05f, Quaternion.LookRotation(b - a));
                s.Box(foot + Vector3.up * (under - reach * .45f) + dir * .1f, alongZ ? new Vector3(.2f, reach * .9f, .34f) : new Vector3(.34f, reach * .9f, .2f), "Chocolate", .05f);
            }
        }
        // 天井の梁から吊る。ひもに当たり判定はない。
        static void Ropes(Skin s, Pad p)
        {
            if (!p.Disc && p.kind == "tray" && p.id != "Lookout") return;
            var c = p.Center; float bx = Near(BeamX, c.x), bz = Near(BeamZ, c.z);
            var top = Mathf.Abs(bx - c.x) < Mathf.Abs(bz - c.z) ? new Vector3(bx, Ceiling, c.z) : new Vector3(c.x, Ceiling, bz);
            var points = p.Disc ? new[] { Around(0, 3, p.r - .14f), Around(1, 3, p.r - .14f), Around(2, 3, p.r - .14f) }
                : new[] { new Vector3(p.x0 - c.x + .12f, 0, p.z0 - c.z + .12f), new Vector3(p.x1 - c.x - .12f, 0, p.z0 - c.z + .12f), new Vector3(p.x0 - c.x + .12f, 0, p.z1 - c.z - .12f), new Vector3(p.x1 - c.x - .12f, 0, p.z1 - c.z - .12f) };
            var knot = c + (top - c).normalized * Mathf.Min(p.Disc && p.r > 2f ? 5f : 3.4f, (top - c).magnitude * .8f);
            foreach (var o in points) s.Rod(c + o - Vector3.up * .05f, knot, .035f, "Cream", 6);
            s.Rod(knot, top, .05f, "Cream", 6); s.Disc(knot + Vector3.up * .16f, .16f, .32f, "Pink", .12f, 10);
        }
        static float Near(float[] list, float v) { float best = list[0]; foreach (var f in list) if (Mathf.Abs(f - v) < Mathf.Abs(best - v)) best = f; return best; }

        static void Structure()
        {
            var g = Group("Structure", solid); var s = new Skin();
            // 天井の梁と小屋組み
            foreach (float z in BeamZ)
            {
                s.Box(new Vector3(-242.5f, Ceiling + .35f, z), new Vector3(46.4f, .7f, .6f), "Chocolate", .08f);
                if (z > -264f && z < -243f) continue;
                s.Box(new Vector3(-242.5f, 48f, z), new Vector3(.5f, 10.6f, .5f), "Chocolate", .06f);
                foreach (int k in new[] { -1, 1 }) s.Box(new Vector3(-242.5f + k * 5.5f, 46.8f, z), new Vector3(.4f, 13f, .4f), "Chocolate", .06f, Quaternion.Euler(0, 0, k * 52f));
            }
            foreach (float x in BeamX) s.Box(new Vector3(x, Ceiling + .25f, -254.3f), new Vector3(.5f, .5f, 50f), "Chocolate", .07f);
            s.Emit("Roof_Timber", visual);
            // 壁の柱と横木
            foreach (float z in new[] { -276f, -256f, -248f, -232f }) Post(s, g, new Vector3(-265.6f, 21.25f, z), new Vector3(.4f, 42.5f, .6f));
            foreach (float x in new[] { -263f, -250.5f }) Post(s, g, new Vector3(x, 21.25f, -229.4f), new Vector3(.6f, 42.5f, .4f));
            Post(s, g, new Vector3(-228f, 21.25f, -229.4f), new Vector3(.6f, 42.5f, .4f));
            foreach (float x in new[] { -263f, -252f, -241f, -233f }) Post(s, g, new Vector3(x, 32f, -279.65f), new Vector3(.6f, 21f, .4f));
            s.Box(new Vector3(-242.5f, 31.2f, -279.7f), new Vector3(46f, .5f, .25f), "Chocolate", .05f).Box(new Vector3(-242.5f, 21.25f, -279.72f), new Vector3(46f, .5f, .2f), "Berry", .05f);
            s.Box(new Vector3(-265.65f, 21.25f, -260.6f), new Vector3(.2f, .5f, 38f), "Berry", .05f);
            s.Emit("Wall_Timber", visual);
            // 作業場を支える飴の柱（C入口の通り道は避ける）
            foreach (var q in new[] { new Vector2(-264, -243), new Vector2(-252.3f, -243), new Vector2(-252.3f, -266), new Vector2(-264, -278), new Vector2(-252.3f, -278), new Vector2(-242, -268.2f), new Vector2(-242, -278.2f), new Vector2(-228, -268.2f), new Vector2(-221, -278.2f) })
            {
                SolidDisc("FloorPillar", new Vector3(q.x, 20.4f, q.y), .55f, 20.4f, g); s.Lathe(new Vector3(q.x, 0, q.y), new[] { new Vector2(.5f, 0), new Vector2(.5f, 20.4f) }, "White", 16);
                for (float y = .6f; y < 20; y += 1.6f) s.Disc(new Vector3(q.x, y + .8f, q.y), .55f, .8f, "Pink", .1f, 16);
            }
            s.Emit("Floor_Pillars", visual);
            SolidDisc("CakeStand_Stem", new Vector3(-244.5f, 20.3f, -251f), 1f, 20.3f, g);
            // 調理台の脚、陳列棚の支柱
            foreach (float x in new[] { -261.3f, -255.2f }) foreach (float z in new[] { -254.8f, -246.7f }) Leg(s, g, x, z, .9f, 21f, 23.7f, "Wafer");
            foreach (float z in new[] { -244.6f, -242.2f })
            {
                foreach (float x in new[] { -264.3f, -259.7f }) Leg(s, g, x, z, .24f, 21f, 25.4f, "Chocolate");
                foreach (float x in new[] { -259.1f, -255.6f }) Leg(s, g, x, z, .24f, 21f, 27f, "Chocolate");
                foreach (float x in new[] { -255f, -252.4f }) Leg(s, g, x, z, .24f, 21f, 27.7f, "Chocolate");
            }
            Solid("Shelf_LowerBoard", new Vector3(-258.4f, 22.9f, -243.4f), new Vector3(12f, .3f, 2.4f), g); s.Box(new Vector3(-258.4f, 22.9f, -243.4f), new Vector3(12f, .3f, 2.4f), "Biscuit", .05f);
            for (int i = 0; i < 6; i++) for (int k = 0; k < 3; k++) s.Model(Kit + "CookieSmall", new Vector3(-263.4f + i * 2f + (k == 2 ? .4f : k * .85f), 23.05f + (k == 2 ? .16f : 0), -243.4f + (k - 1) * .3f), Quaternion.Euler(0, i * 50 + k * 90, 0), null, 1f);
            s.Emit("Furniture_Legs", visual);
        }
        static void Post(Skin s, Transform g, Vector3 c, Vector3 size) { Solid("WallPost", c, size, g); s.Box(c, size, "Chocolate", .06f); }
        static void Leg(Skin s, Transform g, float x, float z, float w, float y0, float y1, string mat)
        {
            var c = new Vector3(x, (y0 + y1) / 2, z); var size = new Vector3(w, y1 - y0, w); Solid("Leg", c, size, g); s.Box(c, size, mat, .06f);
        }

        static void Props()
        {
            var g = Group("Props", solid); var s = new Skin();
            // 入口の目隠し棚：最初は工房の奥が見えない
            Solid("Entrance_Screen", new Vector3(-258.6f, 27.4f, -269.1f), new Vector3(.3f, 3.8f, 5.7f), g);
            s.Box(new Vector3(-258.6f, 27.4f, -269.1f), new Vector3(.2f, 3.6f, 5.5f), "Wafer", .04f).Box(new Vector3(-258.6f, 29.25f, -269.1f), new Vector3(.42f, .26f, 5.9f), "Chocolate", .06f);
            foreach (float z in new[] { -271.85f, -269.1f, -266.35f }) s.Box(new Vector3(-258.6f, 27.35f, z), new Vector3(.36f, 3.7f, .3f), "Chocolate", .06f);
            s.Emit("Entrance_Screen", visual);
            // 調理台の上と下
            Put(s, g, "Bowl", new Vector3(-256.4f, 24.3f, -247.7f), 60, 1f, 1.5f, 1.55f); s.Emit("Mixing_Bowl", visual);
            Solid("PipingBag", new Vector3(-260.9f, 24.85f, -253.3f), new Vector3(1f, 1.1f, 2.9f), g); s.Model(Kit + "PipingBag", new Vector3(-260.9f, 24.3f, -253.3f), Quaternion.Euler(0, 90, 0)); s.Emit("Piping_Bag", visual);
            Put(s, g, "Jar", new Vector3(-259.6f, 21f, -247.6f), 0, 1f, .6f, 1.6f); Put(s, g, "Jar", new Vector3(-257.9f, 21f, -248f), 40, 1.1f, .66f, 1.75f);
            Put(s, g, "Jar", new Vector3(-220.2f, 35.5f, -242.7f), 0, .9f, .55f, 1.45f); Put(s, g, "Jar", new Vector3(-220.3f, 35.1f, -257.5f), 30, 1f, .6f, 1.6f); Put(s, g, "Jar", new Vector3(-220.3f, 35.5f, -233.5f), 60, 1f, .6f, 1.6f);
            Put(s, g, "Jar", new Vector3(-220.3f, 27f, -254f), 10, 1f, .6f, 1.6f); s.Emit("Candy_Jars", visual);
            Put(s, g, "FlourSack", new Vector3(-262.8f, 21f, -277.6f), 0, 1.4f, 1.1f, 2f); Put(s, g, "FlourSack", new Vector3(-260.2f, 21f, -278.1f), 0, 1.1f, .9f, 1.6f); Put(s, g, "FlourSack", new Vector3(-238.5f, 21f, -278.2f), 0, 1.2f, 1f, 1.7f); s.Emit("Flour_Sacks", visual);
            // ケーキ台の飾り
            var cake = WorkshopPlan.ById["CakeStand"].Center;
            SolidDisc("CakeStand_Strawberry", cake + Vector3.up * 2.1f, 1.1f, 2.1f, g); s.Model(Art + "WhippedCream.prefab", cake, Quaternion.identity, new Vector3(2.8f, .9f, 2.8f), 1f, "White");
            s.Model(Art + "Strawberry.prefab", cake + Vector3.up * .5f, Quaternion.Euler(0, 20, 0), null, 2.3f); s.Emit("CakeStand_Strawberry", visual);
            // オーブンの煙突と背板
            Solid("Oven_Back", new Vector3(-226f, 27.8f, -279.2f), new Vector3(7.6f, 4f, .8f), g); s.Box(new Vector3(-226f, 27.8f, -279.2f), new Vector3(7.6f, 4f, .8f), "Chocolate", .15f).Box(new Vector3(-226f, 29.85f, -279.1f), new Vector3(8f, .35f, 1.1f), "Cream", .12f);
            SolidDisc("Oven_Chimney", new Vector3(-226f, 49.5f, -277.7f), 1f, 23.7f, g); s.Lathe(new Vector3(-226f, 25.8f, -277.7f), new[] { new Vector2(1.3f, 0), new Vector2(1.3f, .5f), new Vector2(1f, .9f), new Vector2(1f, 23.2f), new Vector2(1.35f, 23.3f), new Vector2(1.35f, 23.7f), new Vector2(0, 23.7f) }, "Chocolate", 24);
            foreach (float y in new[] { 30f, 34f, 38f }) s.Disc(new Vector3(-226f, y, -277.7f), 1.08f, .35f, "Cream", .1f, 24); s.Emit("Oven_Chimney", visual);
            // グミクマの皿
            s.Disc(WorkshopPlan.GummyPosition + Vector3.up * .03f, 2.2f, .08f, "Berry", .03f, 32).Disc(WorkshopPlan.GummyPosition + Vector3.up * .035f, 1.9f, .06f, "Cream", .02f, 32); s.Emit("Gummy_Plate", visual);
            // 出口バルコニーの手すり
            for (float x = -245.5f; x < -232.4f; x += 1f) s.Model(Kit + "Railing", new Vector3(x, 38f, -234.35f), Quaternion.identity);
            foreach (float x in new[] { -245.9f, -241.3f, -236.7f, -232.1f }) s.Model(Kit + "RailPost", new Vector3(x, 38f, -234.35f), Quaternion.identity);
            Solid("Balcony_Rail", new Vector3(-239f, 38.5f, -234.35f), new Vector3(14f, 1f, .2f), g); s.Emit("Balcony_Rail", visual);
            // 明かり
            var lights = Group("Lights", root);
            foreach (var q in new[] { new Vector3(-258f, 34.5f, -270f), new Vector3(-251.5f, 31f, -250.5f), new Vector3(-236f, 30f, -272f), new Vector3(-240f, 41f, -239f), new Vector3(-229f, 40.5f, -250.5f) })
            {
                s.Model(Kit + "Lamp", q, Quaternion.identity, null, 1.15f); s.Rod(q, new Vector3(q.x, Ceiling, q.z), .04f, "Chocolate", 6); Lamp(lights, q - Vector3.up * 1.3f, new Color(1f, .82f, .6f), 15f, 14f);
            }
            s.Emit("Pendant_Lamps", visual); Lamp(lights, new Vector3(-226.5f, 22.8f, -271f), new Color(1f, .5f, .2f), 11f, 16f);
            foreach (var q in new[] { new Vector3(-265.4f, 30.5f, -274f), new Vector3(-219.6f, 33.4f, -262f), new Vector3(-250.5f, 34f, -229.8f), new Vector3(-265.4f, 31.4f, -245f) }) s.Model(Kit + "Ivy", q, Quaternion.identity, null, 1.5f);
            s.Emit("Ivy", visual);
        }
        static void Put(Skin s, Transform g, string model, Vector3 p, float yaw, float scale, float r, float h)
        {
            SolidDisc(model, p + Vector3.up * h, r, h, g); s.Model(Kit + model, p, Quaternion.Euler(0, yaw, 0), null, scale);
        }
        static void Lamp(Transform g, Vector3 p, Color c, float range, float power)
        {
            var o = new GameObject("WarmLight"); o.transform.SetParent(g, false); o.transform.position = p; var l = o.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = power; l.shadows = LightShadows.None;
        }

        static void Gimmicks()
        {
            var g = Group("Gimmicks", root);
            var bear = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GirlsFall/GummyBouncePrototype_20261129/Prefabs/GummyBear_Rainbow.prefab"));
            bear.name = "Workshop_GummyBear"; bear.transform.SetParent(g, false); bear.transform.position = WorkshopPlan.GummyPosition;
            var mallow = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GirlsFall/MarshmallowPrototype_20261130/Prefabs/Marshmallow_White.prefab"));
            mallow.name = "Workshop_Marshmallow"; mallow.transform.SetParent(g, false); mallow.transform.position = WorkshopPlan.ById["Mallow_Plate"].Center; mallow.transform.rotation = Quaternion.Euler(0, 180, 0);
        }
    }
}
