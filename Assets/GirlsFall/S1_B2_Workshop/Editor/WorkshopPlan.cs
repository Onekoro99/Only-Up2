using System.Collections.Generic;
using UnityEngine;

namespace GirlsFall.Workshop.Editor
{
    // B2お菓子工房の足場一覧。寸法はすべてメートル、topは足場の上面の高さ。
    public sealed class Pad
    {
        public string id, kind;
        public float x0, x1, z0, z1, top, th, r;
        public bool Disc { get { return r > 0f; } }
        public Vector3 Center { get { return new Vector3((x0 + x1) / 2f, top, (z0 + z1) / 2f); } }

        // 縁からinset以上内側で、pにいちばん近い点。
        public Vector3 Closest(Vector3 p, float inset)
        {
            if (Disc)
            {
                var d = p - Center; d.y = 0f;
                return Center + Vector3.ClampMagnitude(d, Mathf.Max(0f, r - inset));
            }
            float ix = Mathf.Min(inset, (x1 - x0) / 2f), iz = Mathf.Min(inset, (z1 - z0) / 2f);
            return new Vector3(Mathf.Clamp(p.x, x0 + ix, x1 - ix), top, Mathf.Clamp(p.z, z0 + iz, z1 - iz));
        }
    }

    public static class WorkshopPlan
    {
        public const float Floor = 21f;
        public static readonly List<Pad> Pads = new List<Pad>();
        public static readonly Dictionary<string, Pad> ById = new Dictionary<string, Pad>();

        static void B(string id, float x0, float x1, float z0, float z1, float top, float th, string kind)
        {
            Add(new Pad { id = id, x0 = x0, x1 = x1, z0 = z0, z1 = z1, top = top, th = th, kind = kind });
        }
        static void D(string id, float x, float z, float r, float top, float th, string kind)
        {
            Add(new Pad { id = id, x0 = x - r, x1 = x + r, z0 = z - r, z1 = z + r, r = r, top = top, th = th, kind = kind });
        }
        static void Add(Pad p) { Pads.Add(p); ById[p.id] = p; }

        // 坂。aからbの上面の中心線を結ぶ1枚の連続した面。
        public sealed class Slope { public string id; public Vector3 a, b; public float width, th = .5f; }
        public static readonly List<Slope> Slopes = new List<Slope>();
        static void S(string id, float ax, float ay, float az, float bx, float by, float bz, float width)
        {
            Slopes.Add(new Slope { id = id, a = new Vector3(ax, ay, az), b = new Vector3(bx, by, bz), width = width });
        }

        static WorkshopPlan()
        {
            // W2からB3を通ってW3へ戻る既存の道の作り直し
            B("B3_A", -213f, -209.2f, -263f, -254f, 28f, .5f, "path");
            S("B3_Slope_1", -209.2f, 28f, -261f, -206f, 28.5f, -261f, 3.9f);
            B("B3_B", -206f, -201.5f, -262.95f, -257.2f, 28.5f, .5f, "path");
            B("B3_Crate", -205.2f, -201.6f, -259.3f, -257.2f, 30.2f, 1.7f, "crate");
            B("B3_Upper", -205.2f, -201.6f, -257.1f, -255.5f, 31.9f, 1.6f, "crate");
            S("B3_Slope_2", -203.4f, 31.9f, -255.5f, -203.4f, 33f, -246f, 3.6f);
            B("B3_F", -205.2f, -200.5f, -246f, -244.5f, 33f, .5f, "path");
            S("B3_Slope_3", -202.05f, 33f, -244.5f, -202.05f, 34.5f, -237.5f, 3.1f);
            B("B3_G", -204f, -201f, -237.5f, -232.5f, 34.5f, .5f, "path");
            S("B3_Slope_4", -204f, 34.5f, -235.8f, -218.8f, 35.5f, -235.8f, 3.4f);
            B("B3_H", -212f, -207.3f, -253.95f, -250.4f, 29f, .5f, "path");
            S("B3_Slope_5", -209.1f, 29f, -250.4f, -209.1f, 30.2f, -247.8f, 3.4f);

            // B3の室内階段。1階(29m)から屋上(32m)、屋上から北のバルコニー(34.5m)へ上がる。
            B("B3_Bay", -206.8f, -197.5f, -255f, -249f, 29f, .5f, "path");
            S("B3_Stair", -198.95f, 29f, -249f, -198.95f, 32f, -244f, 2.9f);
            B("B3_StairTop", -200.4f, -197.5f, -244f, -240f, 32f, .5f, "path");
            S("B3_RoofRamp", -196.25f, 32f, -242f, -196.25f, 34.5f, -237.5f, 2.5f);

            // バルコニーから、東の丸い受け皿の台(35m)まで。
            B("B3_Balcony", -201f, -195f, -237.5f, -232.5f, 34.5f, .5f, "path");
            B("B3_EastCorner", -195f, -191f, -237.5f, -228.25f, 34.5f, .5f, "path");
            S("B3_EastSlope", -191f, 34.5f, -230f, -180f, 35f, -230f, 3.5f);
            B("B3_EastLip", -180f, -179.6f, -231.75f, -228.25f, 34.99f, .5f, "path"); // 台の丸い縁とのすき間をふさぐ。面が重なってちらつかないよう1cm低い

            // 入口と作業場
            B("Entrance", -265.8f, -258.4f, -272f, -264f, 25.5f, .6f, "gallery");
            B("Crate_High", -265f, -262.2f, -263.9f, -261.1f, 23.95f, 2.95f, "crate");
            B("Crate_Low", -265f, -262.2f, -261f, -258.2f, 22.4f, 1.4f, "crate");
            B("Floor_West", -265.7f, -251f, -279.7f, -241.5f, Floor, .6f, "floor");
            B("Floor_South", -251f, -219.4f, -279.7f, -267f, Floor, .6f, "floor");
            D("CakeStand", -244.5f, -251f, 4.9f, Floor, .7f, "cakestand");

            // 調理台と陳列棚
            B("Table_Stool", -259.6f, -257f, -258.3f, -255.7f, 22.65f, 1.65f, "crate");
            B("Table_Drawer", -254.4f, -252.2f, -252.5f, -249.5f, 22.65f, 1.65f, "drawer");
            B("Table", -262f, -254.5f, -255.5f, -246f, 24.3f, .6f, "table");
            B("Table_CakeBox", -262f, -259.2f, -248.6f, -246f, 25f, .7f, "cake");
            B("Shelf_1", -264.5f, -259.5f, -244.8f, -242f, 25.8f, .4f, "tray");
            B("Shelf_2", -259.3f, -255.4f, -244.8f, -242f, 27.4f, .4f, "tray");
            B("Shelf_3", -255.2f, -252.2f, -244.8f, -242f, 28.1f, .4f, "tray");
            B("Lookout", -250.8f, -248f, -244.6f, -242f, 28.8f, .4f, "tray");
            D("Cookie_N1", -256.6f, -239.3f, 1.4f, 28f, .5f, "cookie");
            D("Cookie_N2", -258f, -235.2f, 1.4f, 28.5f, .5f, "cookie");
            B("WindowA_In", -261f, -255f, -232.4f, -229.3f, 28.5f, .5f, "sill");

            // 外壁（北から西へ回る）
            B("WindowA_Out", -261f, -255f, -228.8f, -225.8f, 28.5f, .5f, "balcony");
            B("Outer_Sign", -265.4f, -262.4f, -228.75f, -226.1f, 29.2f, .5f, "wafer");
            B("Outer_Corner", -270.3f, -266.8f, -231f, -226.4f, 29.9f, .5f, "balcony");
            B("Outer_FlowerBox", -269.6f, -266.6f, -234.2f, -231.1f, 31.5f, 1.2f, "planter");
            B("WindowB_Out", -269.6f, -266.3f, -240.4f, -235.4f, 32.2f, .5f, "balcony");
            B("WindowB_In", -265.8f, -259.5f, -242.2f, -234.6f, 32.2f, .5f, "gallery");

            // 吹き抜けの横断
            B("Beam_1", -257.9f, -248.5f, -239.3f, -237.4f, 32.2f, .6f, "beam");
            D("Cookie_C1", -247.6f, -241.7f, 1.5f, 32.8f, .5f, "cookie");
            D("Cookie_C2", -246.3f, -245.7f, 1.3f, 33.1f, .5f, "cookie");
            D("Chandelier", -243.5f, -250.5f, 3f, 33.4f, .6f, "chandelier");
            D("Cookie_C3", -238.3f, -254.3f, 1.4f, 32.2f, .5f, "cookie");
            B("Cabinet_1", -235.5f, -231f, -258f, -254.5f, 32.9f, 2f, "cabinet");
            B("Cabinet_2", -230.8f, -226.5f, -258f, -254.5f, 34.5f, 2f, "cabinet");
            B("Cabinet_3", -226.3f, -219.4f, -258.5f, -253f, 35.1f, 2f, "cabinet");
            B("Spice_1", -223.2f, -219.4f, -251.6f, -248.4f, 35.5f, .4f, "tray");
            B("Spice_2", -223.2f, -219.4f, -247f, -241.8f, 35.5f, .4f, "tray");
            B("WindowW3_In", -226f, -219.3f, -240.4f, -232.4f, 35.5f, .5f, "gallery");
            B("Balcony_Crate", -229.3f, -226.2f, -234.2f, -231f, 37.2f, 1.6f, "crate");
            B("Balcony", -246f, -230.7f, -234.5f, -229.3f, 38f, .6f, "gallery");

            // オーブン側の分岐
            B("Sack_1", -233.6f, -230.6f, -275.5f, -272.5f, 22.6f, 1.6f, "sack");
            B("Sack_2", -233.6f, -230.6f, -278.7f, -275.7f, 24.2f, 3.2f, "sack");
            B("Oven", -230.4f, -221.5f, -279.5f, -272.5f, 25.8f, 4.8f, "oven");
            B("East_1", -223.8f, -219.4f, -271.1f, -268.2f, 26.4f, .4f, "tray");
            B("East_2", -223.8f, -219.4f, -266.8f, -264f, 27f, .4f, "tray");
            B("East_3", -223.8f, -219.4f, -262.6f, -258.6f, 27f, .4f, "tray");
            D("Mallow_Plate", -221.8f, -256.3f, 1f, 26.4f, .4f, "plate");
            B("WindowW2_In", -224.6f, -219.3f, -255f, -240.6f, 27f, .5f, "gallery");
            B("W2_Out", -218.8f, -212.3f, -253f, -242f, 27f, .5f, "balcony");
            B("W2_Crate", -218.6f, -216.2f, -251.2f, -248.9f, 28.6f, 1.6f, "crate");
            B("W2_Awning", -218.7f, -215.4f, -248.8f, -246.2f, 30.2f, .4f, "awning");

            // グミクマからの近道
            D("Hard_1", -246f, -263.2f, 1.5f, 26.8f, .5f, "cookie");
            D("Hard_2", -240.9f, -260.6f, 1f, 27.4f, .5f, "cookie");
            B("Hard_Box1", -241.8f, -239.9f, -259.5f, -256.8f, 29f, .8f, "candybox");
            B("Hard_Beam", -247.6f, -243.2f, -257.6f, -256.8f, 29.6f, .4f, "beam");
            B("Hard_Box2", -249.6f, -247.8f, -258.1f, -256.2f, 31.2f, .8f, "candybox");
            D("Hard_3", -247f, -252.5f, .9f, 31.8f, .4f, "cookie");
        }

        public static readonly Vector3 GummyPosition = new Vector3(-246f, Floor, -269.6f);

        // 走破テスト用。"移動方法 足場ID"。@x,zは同じ床の上を歩く経由点。
        public static readonly string[] Normal =
        {
            "start Entrance", "walk @-263.6,-265", "drop Crate_High", "drop Crate_Low", "walk @-263.6,-256.9", "at Floor_West", "walk @-258.3,-260.5",
            "climb Table_Stool", "climb Table", "jump Table_CakeBox", "jump Shelf_1", "climb Shelf_2",
            "jump Cookie_N1", "jump Cookie_N2", "jump WindowA_In", "walk @-258,-227.3", "at WindowA_Out", "jump Outer_Sign", "jump Outer_Corner",
            "climb Outer_FlowerBox", "jump WindowB_Out", "walk @-262,-238.3", "at WindowB_In", "jump Beam_1", "jump Cookie_C1", "jump Cookie_C2",
            "jump Chandelier", "jump Cookie_C3", "jump Cabinet_1", "climb Cabinet_2", "jump Cabinet_3", "jump Spice_1", "jump Spice_2",
            "jump WindowW3_In", "climb Balcony_Crate", "jump Balcony", "walk @-240,-231.5", "walk @-240,-225"
        };
        public static readonly string[] Oven =
        {
            "start Floor_South", "walk @-236,-271", "climb Sack_1", "climb Sack_2", "climb Oven",
            "jump East_1", "jump East_2", "jump East_3", "mallow WindowW2_In", "walk @-221.5,-245.5", "walk @-214,-245.5", "at W2_Out", "jump B3_A", "walk @-210.5,-261", "walk @-204,-261", "at B3_B",
            "climb B3_Crate", "climb B3_Upper", "walk @-203,-245.3", "walk @-202.2,-236", "walk @-210,-236", "walk @-222,-236"
        };
        public static readonly string[] Hard =
        {
            "start Floor_South", "gummy Hard_1", "dash Hard_2", "climb Hard_Box1", "jump Hard_Beam", "climb Hard_Box2", "dash Hard_3", "climb Chandelier"
        };
        public static readonly string[] StairsUp =
        {
            "start B3_H", "walk @-205.5,-252", "walk @-199,-251.5", "walk @-198.95,-243", "walk @-196.25,-243.2", "walk @-196.25,-236.5", "walk @-198,-235", "walk @-202.5,-235"
        };
        public static readonly string[] StairsDown =
        {
            "start B3_G", "walk @-198,-235", "walk @-196.25,-236.5", "walk @-196.25,-243.2", "walk @-198.95,-243", "walk @-199,-251.5", "walk @-205.5,-252", "walk @-209.5,-252"
        };
        public static readonly string[] EastOut =
        {
            "start B3_G", "walk @-198,-235", "walk @-193,-235", "walk @-193,-230", "walk @-183,-230", "walk @-176,-230"
        };
        public static readonly string[] EastBack =
        {
            "start B3_EastCorner", "walk @-193,-230", "walk @-183,-230", "walk @-176,-230", "walk @-183,-230", "walk @-193,-230", "walk @-193,-235", "walk @-198,-235", "walk @-202.5,-235"
        };
        public static readonly string[] Extra =
        {
            "start Floor_South", "walk @-253,-272", "at Floor_West", "walk @-251.5,-256", "walk @-251.6,-251", "climb Table_Drawer", "climb Table", "walk @-251.7,-248", "at Floor_West", "jump CakeStand", "jump Floor_West",
            "walk @-252,-260.5", "walk @-263.6,-256.9", "climb Crate_Low", "climb Crate_High", "climb Entrance",
            "start Shelf_2", "jump Shelf_3", "jump Lookout", "jump Shelf_3", "start W2_Out", "walk @-214.3,-250", "climb W2_Crate", "climb W2_Awning", "start B3_A", "jump B3_H", "walk @-209.1,-247.2"
        };
    }
}
