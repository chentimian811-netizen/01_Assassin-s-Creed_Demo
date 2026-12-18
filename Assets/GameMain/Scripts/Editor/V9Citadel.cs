using UnityEngine;

public sealed partial class V9WhiteboxBuilder
{
    private void Citadel()
    {
        Zone("S2  金枝之门  /  失冠双塔");
        for (int k = -1; k <= 1; k += 2) GateTower(k);

        // 拱券、金枝和门楣独立于门扇，解锁后仍可从广场辨认地标。
        Block("Tympanum", 0, 15, 142, 13, 10, 2.5f, Dark);
        Arch(0, 0, 140.4f, 10, 10);
        Arch(0, 0, 139.6f, 11.5f, 11.5f, false, Wall);
        Branch(0, 10.9f, 140, 1.06f);
        Block("Gilt sill", 0, 10.3f, 140.3f, 10, .24f, 1, Trim, false);
        Block("Machicolation", 0, 19.8f, 142, 14, 1.4f, 4, Pale);
        for (int i = -3; i <= 3; i++)
            if (i != 2) Block("Merlon", i * 1.88f, 21.2f, 141, 1.2f, 1.55f, 1.5f);

        m_gate = Group("Golden gate", 0, 0, 142);
        var keep = m_zone;
        m_zone = m_gate.transform;
        for (int k = -1; k <= 1; k += 2)
        {
            Block("Oak leaf", k * 2.5f, 5, 142, 5, 10, .84f, Shadow);
            Block("Seal seam", k * .19f, 5, 141.53f, .12f, 10, .12f, Gold, false);
            for (int i = 0; i < 3; i++)
            {
                Block("Coffer", k * 2.5f, 1.72f + 3.25f * i, 141.51f, 3.83f, 2.9f, .18f, Dark, false);
                Block("Hinge", k * 3.05f, .24f + 3.25f * i, 141.36f, 3.85f, .16f, .23f, Trim, false);
            }
        }
        m_zone = keep;

        GateCourt();
        FuneralChapel();
        CrownSkyline();
    }

    private void GateTower(int side)
    {
        float x = 11 * side;
        bool ruined = side > 0;
        float h = ruined ? 26 : 31;
        Block("Jamb", side * 5.75f, 5, 142, 1.5f, 10, 2.4f, Wall);
        Block("Gate pier", x, h / 2, 142, 9.8f, h, 10);
        Block("Basement", x, 1.75f, 142, 10.6f, 3.5f, 11, Dark);
        Block("Shoulder", x, 3.6f, 142, 10.9f, .52f, 11.6f, Pale);
        Block("Cornice", x, h - .55f, 142, 10.6f, 1.1f, 11, Pale);
        Block("String course", x, h - 1.77f, 142, 10.1f, .44f, 10.5f, Dark);
        for (int j = -1; j <= 1; j += 2)
        {
            float u = x + j * 4.22f;
            float top = h + (ruined && j > 0 ? -6 : 3);
            Block("Angle turret", u, top / 2, 137, 2.2f, top, 2.2f, Wall, true, PrimitiveType.Cylinder);
            Block("Drum", u, top - .65f, 137, 2.77f, 1.3f, 2.77f, Pale, false, PrimitiveType.Cylinder);
            if (top > h) Spire(u, top, 137, 2.7f, 5.2f);
            for (int i = 0; i < 3; i++)
                Block("Arrow slit", x + j * 2.53f, 7 + 7 * i, 136.95f, .46f, 3.5f, .14f, Shadow, false);
        }

        // 西塔保留钟冠。东塔露出坍塌的芯墙与残存的悬挑石。
        if (!ruined)
        {
            Block("Lantern", x, h + 2, 142, 7.4f, 4, 7.4f, Dark);
            for (int i = -1; i <= 1; i++)
                Block("Lancet", x + i * 2, h + 2, 138.23f, 1.13f, 3.67f, .25f, Shadow, false);
            Spire(x, h + 4, 142, 10.8f, 12);
        }
        else
        {
            Block("Split crown", x - 2.6f, h + 2.6f, 143, 3.9f, 6, 6.2f);
            Block("Fracture", x + .3f, h + .55f, 144, 3.5f, 3.7f, 6.2f, Dark)
                .transform.rotation = Quaternion.Euler(0, 11, -27);
            for (int i = 0; i < 4; i++)
                Block("Broken tooth", x - 3 + 2 * i, h + .86f - .2f * i, 137.4f, 1.15f, 2.1f, 1.2f);
        }

        float pin = h - 3;
        Block("Standard", x, pin, 136.42f, 4.8f, .3f, .7f, Trim, false);
        Block("Burgundy", x, pin - 5.55f, 136.28f, 3.54f, 11, .18f, Red, false);
        Block("Gold line", x, pin - 1.6f, 136.15f, 3.54f, .16f, .1f, Trim, false);
        for (int i = -2; i <= 2; i++)
        {
            float length = 1.15f + (ruined ? (i + 7) * 3 % 5 : 4 - Mathf.Abs(i) * 1.75f);
            Block("Torn hem", x + .708f * i, pin - 11 - length / 2, 136.28f, .7f, length, .18f, Red, false);
        }
        Block("Curtain wall", side * 28, 8, 142, 26, 16, 3.5f);
        Block("Coping", side * 28, 16, 142, 26, 1, 4.4f, Pale);
        for (int i = 0; i < 8; i++)
            if (!ruined || i != 2 && i != 3)
                Block("Merlon", side * (17.5f + 3 * i), 17.5f, 141, 1.7f, 2.3f, 1.65f);
    }

    private void GateCourt()
    {
        Zone("S3  内城前庭  /  西北祈祷室");
        Slab(-18, 14, 142, 170);
        Slab(-4, 4, 170, 176);
        Z(-18, 142, 170, 0, 9);
        X(170, -18, -4, 0, 12);
        X(170, 4, 18, 0, 13);
        Z(-4, 170, 176, 0, 10);
        Z(4, 170, 176, 0, 10);
        for (int i = 0; i < 4; i++)
        {
            Column(-16.5f, 0, 149 + 4 * i, i == 1 ? 3 : 11);
            if (i > 1) Block("Broken entablature", -16.5f, 11.5f, 149 + 4 * i, 2.5f, 1.1f, 4);
        }
        X(162, -18, -9, 0, 7);
        X(162, -5, -4, 0, 7);
        Arch(-7, 0, 162, 4, 4.5f);
        Block("Prayer roof", -11, 7.6f, 166, 14, 1, 8);
        Hearth(2, -13, 0, 166);
        Marker("Sentinel", 1.7f, 0, 158, 2.3f);
        Marker("Acolyte", -7, 0, 153);
        Block("Broken shrine", 7, .91f, 157, 4, 1.82f, 4, Dark);
        Column(7, 1.82f, 157, 3, 1.7f);
        Block("Tumbled shaft", 8, .87f, 161.5f, 1.8f, 7, 1.8f, Wall, true, PrimitiveType.Cylinder)
            .transform.rotation = Quaternion.Euler(0, 15, 90);
        for (int k = -1; k <= 1; k += 2)
            Block("Inlay", k * 2.48f, .012f, 159, .12f, .024f, 34, Trim, false);

        // 绕行者先沿外墙爬升，穿过观战平台后横向落回前庭，避开中线的守门者。
        Zone("S2a  东城墙  /  +5 m");
        Slab(14, 18, 142, 151);
        Stairs(16, 151, 16, 161, 0, 5, 4);
        Slab(14, 18, 161, 170, 5);
        Stairs(14, 168, 4, 168, 5, 0, 4);
        Z(18, 142, 170, 0, 7);
        Z(14, 151, 166, 0, 6.1f);
        X(166, 4, 14, 0, 6.1f);
        Arch(14, 0, 149, 3.8f, 4.6f, true);
        LightAt(16, 2, 151);
        Marker("Watch", 17.1f, 5, 164);
        Pickup(16.8f, 5, 166.5f);
    }

    private void FuneralChapel()
    {
        Zone("S4  雾门  /  金枝礼拜堂");
        Arch(0, 0, 170, 7, 7.5f);
        Arch(0, 0, 175, 7, 7.5f, false, Trim);
        Block("Mist threshold", 0, .02f, 175, 7, .04f, 1.4f, Pale, false);
        Block("Narthex", 0, 11.5f, 173, 8.3f, .8f, 6, Dark);
        LightAt(0, 3.6f, 175, false, 12);

        Slab(-16, 16, 176, 208);
        X(208, -10, 10, 0, 24);
        for (int k = -1; k <= 1; k += 2)
        {
            Z(k * 16, 182, 202, 0, 16);
            X(176, k * 7 - 3, k * 7 + 3, 0, 16);
            for (int j = -1; j <= 1; j += 2)
                Block("Octagon", k * 13, 9, 192 + j * 13, 8.72f, 18, .72f)
                    .transform.rotation = Quaternion.Euler(0, k * j * 45, 0);

            // 中部净空保留给首领，散落的装饰和遗存侧拱只压在场边。
            for (int i = 0; i < 4; i++)
            {
                float z = 183 + i * 6;
                bool broken = k > 0 && (i == 1 || i == 2);
                Column(k * 14, 0, z, broken ? 4.3f + i : 17, 1.72f);
                if (broken) continue;
                Beam("Rib", new Vector3(k * 14, 17, z), new Vector3(k * 7, 23, z), .82f, .96f, Pale);
                Beam("Rib", new Vector3(k * 7, 23, z), new Vector3(0, 26, z), .82f, .96f, Pale);
                Block("Standard", k * 15.6f, 10, z + 1.62f, .16f, 11, 2.55f, Red, false);
            }
            Column(k * 8, 0, 206, 23, 1.82f);
            Block("Choir", k * 8, 24, 206, 3.6f, 2, 4, Pale);
            Spire(k * 8, 25, 206, 4, 8);
            Block("Candle", k * 5.5f, 2, 204, 1.3f, 4, 1.3f, Dark);
            Block("Flame", k * 5.5f, 4.5f, 204, .68f, 1, .68f, Fire, false);
            LightAt(k * 5.5f, 5.3f, 204, true, 14);
        }
        Block("Ridge", 0, 26, 192, 1, 1, 20, Wall, false);
        Block("Retable", 0, 11, 207.2f, 12.8f, 22, 1.4f, Shadow);
        Arch(0, 0, 206, 12.4f, 14);
        Branch(0, 4.6f, 206.1f, 1.72f);
        Block("Plinth", 0, .62f, 205.4f, 10, 1.24f, 4, Pale);
        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.PI / 8;
            Block("Inlay", 10 * Mathf.Sin(a), .015f, 192 + 10 * Mathf.Cos(a), 3.98f, .03f, .16f, Trim, false)
                .transform.rotation = Quaternion.Euler(0, i * 22.5f, 0);
        }
        Marker("Keeper", 0, 0, 194, 3.1f);
    }

    private void CrownSkyline()
    {
        Zone("BG  旧王城  /  远景");
        // 远景分两层，残破引桥与高处的城堡让门楼后的天际线有纵深。
        for (int k = -1; k <= 1; k += 2)
        {
            for (int i = 0; i < 5; i++)
            {
                float x = k * (32 + i * 15);
                float height = 32 + (i * 13 + k * 5) % 18;
                float z = 160 + 13 * (i % 3);
                Block("Aqueduct pier", x, height / 2 - 10, z, 11, height + 20, 13, Dark, false);
                Block("Crown", x, height, z, 13, 2, 15, Wall, false);
                if ((i + k) % 3 != 0) Spire(x, height + 1, z, 16, 16 + i, Dark);
                if (i != 1) Block("Span", x + k * 7.5f, 20, z + 6, 18, 7, 8, Dark, false);
            }
            for (int i = 0; i < 6; i++)
            {
                float x = k * (10 + i * 18);
                float z = 236 + (i % 2) * 18;
                float h = 54 + (i * 11 + k * 7) % 34;
                Block("Donjon", x, h / 2 - 9, z, 23, h + 18, 23, Dark, false);
                Block("Lantern", x, h + 5, z, 13, 11, 13, Wall, false);
                Spire(x, h + 10, z, 18, 21 + i * 2);
            }
        }
    }

    private static void CheckCitadel()
    {
        Use();
        Require(!GameObject.Find("Golden gate"), "Golden gate opens with seal");
        Walk(0, 149);
        Walk(16, 149);
        Walk(16, 163, 5);
        Walk(16, 168, 5);
        Walk(2, 168);
        Walk(0, 167);
        Walk(0, 149);
        Walk(0, 158);
        Walk(-7, 158);
        Walk(-7, 166);
        Walk(-12, 166);
        Use();
        Walk(0, 166);
        Walk(0, 174);
        Shot("chapel", new Vector3(0, 3, 178), new Vector3(0, 7, 201));
        Walk(0, 192);
    }
}
