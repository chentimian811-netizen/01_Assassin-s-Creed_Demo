using UnityEngine;

/// <summary>V9.1 地下圣骸堡垒。入口向北，穿过蓄水廊后向西折返，借地表井光辨认回程。</summary>
public sealed partial class V9WhiteboxBuilder
{
    private void Underground()
    {
        BurialChamber();
        Cistern();
        BellCourt();
        ChainHall();
        SealChapel();
        WellStairs();
        FuneralGallery();
    }

    private void BurialChamber()
    {
        Zone("B0   守灵室  /  −20 m");
        // 入口只容下两排石棺，走过最低的拱券才看见蓄水廊的纵深。
        Slab(14, 24, 30, 40, -20);
        Slab(14, 24, 30, 40, -14.5f, Dark);
        X(30, 14, 17.5f, -20, 5.5f);
        X(30, 21.5f, 24, -20, 5.5f);
        X(30, 17.5f, 21.5f, -15, .5f);
        Z(14, 30, 40, -20, 5.5f);
        Z(24, 30, 40, -20, 5.5f);
        X(40, 10, 16, -20, 10);
        X(40, 20, 24, -20, 10);
        X(40, 16, 20, -15.7f, 5.7f);
        Arch(18, -20, 40, 4, 2.9f);
        foreach (float x in new[] { 15.35f, 22.65f })
        foreach (float z in new[] { 32.5f, 36.5f })
        {
            Block("石棺座", x, -19.8f, z, 1.8f, .4f, 3.5f, Dark);
            Block("石棺", x, -19.2f, z, 1.4f, .8f, 3, Wall);
            bool shifted = x > 20 && z > 35;
            Block("棺盖", x, -18.68f, z, 1.64f, .25f, 3.2f, Pale)
                .transform.rotation = Quaternion.Euler(0, shifted ? 24 : 0, 0);
            Block("墓铭", x, -18.4f, z + 1.25f, .84f, 2.55f, .32f, Dark);
        }
        LightAt(21, -17.75f, 36.5f, true, 8);
    }

    private void Cistern()
    {
        Zone("B1   泄洪阀室  /  过水渠");
        Slab(2, 22, 40, 68, -20);
        Slab(2, 22, 40, 68, -5, Dark);
        X(40, 2, 10, -20, 15);
        X(40, 10, 22, -10, 5);
        Z(2, 40, 59, -20, 15);
        Z(22, 40, 43, -20, 15);
        Z(22, 43, 49, -14, 9);
        Z(22, 49, 59, -20, 15);
        Z(22, 65, 68, -20, 15);
        Arch(22, -20, 46, 5, 3.25f, true, Trim);
        Arch(5, -20, 48.5f, 5, 3.25f, false, Trim);

        // 冷色溢水给出下层方向，绕开竖井后，再从横桥底穿向断钟。
        Block("溢流", 11, -19.98f, 51, 4, .025f, 17, Water, false);
        Block("转渠", 14.5f, -19.98f, 58, 3, .025f, 3, Water, false);
        Block("出水", 17, -19.98f, 62.25f, 2, .025f, 11.5f, Water, false);
        Block("分水墩", 10.5f, -17.68f, 62, 5, 4.64f, 5.8f, Dark);
        for (int i = 0; i < 3; ++i)
        {
            float z = 51 + i * 2.7f;
            Block("泄水口", 8.26f, -18.55f, z, .26f, 3, 2.3f, Shadow);
            for (int j = -1; j <= 1; j++)
                Block("闸条", 8.45f, -18.55f, z + .6f * j, .12f, 3, .12f, Trim, false);
        }
        PressureDrum();
        Marker("Guard", 14, -20, 58);
        LightAt(10, -17, 49, false, 13);
        LightAt(15, -17, 62, false, 14);

        Zone("B1a   双侧检修梯  /  横跨阀室");
        Slab(22, 28, 43, 49, -20);
        Slab(22, 28, 43, 68, -5, Dark);
        X(43, 22, 28, -20, 15);
        Z(28, 43, 68, -20, 15);
        Stairs(25, 49, 25, 59, -20, -15, 6);
        Stairs(5, 49, 5, 59, -20, -15, 6);
        Z(8, 49, 68, -20, 5);
        Beam("西梯扶手", new Vector3(8, -19.5f, 49), new Vector3(8, -14.5f, 59), .32f, .95f, Wall, true);
        Z(22, 59, 65, -20, 5);

        // 下层从桥下通过，顶净高 4.64 m。两端分别接中庭西廊和东台。
        Slab(-4, 28, 59, 65, -15);
        Slab(-4, 2, 65, 68, -15);
        Slab(22, 28, 65, 68, -15);
        X(59, 8, 22, -15, .95f, Dark);
        X(65, 8, 22, -15, 1.1f, Dark);
        X(65, 2, 8, -15, 10);
        X(59, -4, 2, -15, 10);
        Z(-4, 59, 68, -15, 10);
        Z(2, 65, 68, -15, 10);
        Slab(-4, 2, 59, 68, -5, Dark);
        for (int i = 0; i < 7; i++)
            Block("桥梁铜箍", 9 + i * 2, -15.3f, 62, .14f, .65f, 6.15f, Trim, false);
        LightAt(25, -16, 49);
        LightAt(5, -16, 51);
        LightAt(-1, -12, 63, true, 14);
        Pickup(26.5f, -15, 64);
    }

    private void PressureDrum()
    {
        // 从下层看见阀轮，站到桥上方则能认出同一座竖井的出水管。
        Block("铜覆竖井", 18, -12.5f, 53, 8.4f, 15, 8.4f, Dark, true, PrimitiveType.Cylinder);
        foreach (float h in new[] { -19.4f, -14.6f, -8f })
            Block("竖井束箍", 18, h, 53, 8.82f, .46f, 8.82f, Trim, true, PrimitiveType.Cylinder);
        Vector3 center = new Vector3(18, -16.75f, 48.35f);
        Vector3 Rim(int i) => center + new Vector3(Mathf.Cos(i * Mathf.PI / 8), Mathf.Sin(i * Mathf.PI / 8), 0) * 2;
        for (int i = 0; i < 16; i++)
        {
            Beam("铜轮", Rim(i), Rim(i + 1), .26f, .35f, Trim);
            if (i % 2 == 0) Beam("轮辐", center, Rim(i), .16f, .22f, Red);
        }
        Block("阀心", 18, -16.75f, 48.35f, .96f, 1.2f, .96f, Trim, false, PrimitiveType.Cylinder)
            .transform.rotation = Quaternion.Euler(90, 0, 0);
        for (int i = 0; i < 2; i++)
        {
            float h = -8.5f - i * 2.5f;
            Block("出水管", 9, h, 53, 1.75f, 14, 1.75f, Floor, false, PrimitiveType.Cylinder)
                .transform.rotation = Quaternion.Euler(0, 0, 90);
            for (int j = 0; j < 4; j++)
                Block("管节", 3 + 3 * j, h, 53, 2.1f, .4f, 2.1f, Trim, false, PrimitiveType.Cylinder)
                    .transform.rotation = Quaternion.Euler(0, 0, 90);
        }
        LightAt(18, -16, 46.5f, true, 11);
        LightAt(14, -11, 57.7f, false, 13);
    }

    private void BellCourt()
    {
        Zone("B2   断钟中庭  /  三路汇合");
        Slab(-4, 28, 68, 92, -20);
        Slab(-4, 28, 68, 92, -1, Dark);
        X(68, -4, 2, -10, 9);
        X(68, 2, 13, -20, 19);
        X(68, 19, 22, -20, 19);
        X(68, 13, 19, -12.5f, 11.5f);
        X(68, 22, 28, -10.3f, 9.3f);
        Z(-4, 68, 90, -20, 19);
        Z(28, 68, 92, -20, 19);
        X(92, -4, 4, -20, 19);
        X(92, 10, 28, -20, 19);
        X(92, 4, 10, -11, 10);
        Arch(16, -20, 68, 6, 4.8f);
        Arch(7, -20, 92, 6, 5.5f, false, Trim);

        // 西廊从断钟背后降下，站在残柱旁能看见水渠出口和对面的东台。
        Arch(-1, -15, 68, 4, 3, false, Trim);
        Block("西廊", -1, -17.5f, 70.5f, 6, 5, 5, Dark);
        Z(2, 68, 73, -15, 1);
        X(73, 0, 2, -15, 1);
        Stairs(-2, 73, -2, 83, -15, -20, 4);
        Beam("坡侧封石", new Vector3(0, -18, 73), new Vector3(0, -23, 83), .3f, 6, Dark, true);
        Beam("扶手", new Vector3(0, -14.5f, 73), new Vector3(0, -19.5f, 83), .32f, .95f, Wall, true);
        LightAt(-1, -13, 72, true, 10);

        // 东台从中庭东南侧切入，先俯视落钟，再下到主路。
        Block("东台", 25, -17.5f, 74, 6, 5, 12, Dark);
        Stairs(22, 77, 12, 77, -15, -20, 4);
        Z(22, 68, 75, -15, 1);
        Z(22, 79, 80, -15, 1);
        X(80, 22, 28, -15, 1);
        // 阶侧贴坡封边，不能从踏面下钻进斜坡。
        foreach (float z in new[] { 75, 79 })
        {
            Beam("坡侧封石", new Vector3(12, -23, z), new Vector3(22, -18, z), 6, .3f, Dark, true);
            Beam("扶手", new Vector3(12, -19.5f, z), new Vector3(22, -14.5f, z), .95f, .32f, Wall, true);
        }
        Marker("Archer", 24, -15, 72);

        // 西侧的三束残链和落在地上的铜钟说明穹窿曾有多高。
        foreach (int x in new[] { 0, 19 })
        foreach (int z in new[] { 71, 88 })
            if (x == 0 && z == 71) Column(-3, -15, z, 3.4f, 1.22f);
            else Column(x, -20, z, 18.7f, 2.4f);
        foreach (int z in new[] { 71, 88 })
        {
            Block("钟架", 9.5f, -3, z, 22, 1.45f, 1.6f, Dark);
            Block("铜包边", 9.5f, -3.75f, z, 20, .18f, 1.72f, Trim, false);
        }
        Block("悬梁", 4, -4.2f, 79.5f, 1.8f, 1.25f, 19, Dark);
        foreach (int z in new[] { 76, 79, 82 })
        {
            float length = z == 79 ? 8 : z == 82 ? 4.5f : 6;
            Block("断索", 4, -4.75f - length / 2, z, .21f, length, .21f, Trim);
            Block("链扣", 4, -4.75f - length, z, .45f, .6f, .4f, Dark);
        }
        var parent = m_zone;
        m_zone = Group("堕钟", 3, -17.15f, 78).transform;
        Block("钟身", 3, -16.9f, 78, 4.3f, 4.7f, 4.3f, Dark, true, PrimitiveType.Cylinder);
        Block("甬", 3, -14.2f, 78, 2, .8f, 2, Trim, true, PrimitiveType.Cylinder);
        Block("钟口", 3, -19.3f, 78, 5.6f, .61f, 5.6f, Trim, true, PrimitiveType.Cylinder);
        Block("暗腔", 3, -19.64f, 78, 5, .12f, 5, Shadow, false, PrimitiveType.Cylinder);
        Block("钟舌", 3, -19.8f, 78, .84f, 1.3f, .84f, Trim, true, PrimitiveType.Cylinder);
        m_zone.rotation = Quaternion.Euler(83, -42, 0);
        m_zone.position += Vector3.right * .85f;
        m_zone = parent;
        for (int j = 0; j < 8; ++j)
            Block("坠石", 3.8f + Mathf.Sin(j * 2.3f) * 3.1f, -19.7f, 78 + Mathf.Cos(j * 2.3f) * 5,
                1 + j * .14f, .6f, .9f, j % 2 == 0 ? Wall : Dark)
                .transform.rotation = Quaternion.Euler(j * 6, j * 52, 9);
        Marker("Guard", 11, -20, 84);
        LightAt(6, -15, 74, false, 17);
        LightAt(23, -12, 78, true, 12);
        LightAt(8, -16, 90, true, 14);
    }

    private void ChainHall()
    {
        Zone("B3   锁链大厅  /  篝火 B");
        Slab(-4, 24, 92, 116, -20);
        Slab(-4, 24, 92, 116, -1, Dark);
        Z(24, 92, 116, -20, 19);
        X(116, -3, 12, -20, 19);
        X(116, 12, 18, -20, 13);
        X(116, 18, 24, -20, 19);
        // 与西侧礼堂共用一堵墙。下层开骑士门，上层在桥位单独开洞。
        Z(-4, 90, 98, -20, 19);
        Z(-4, 98, 104, -11, 10);
        Z(-4, 104, 107, -20, 19);
        Z(-4, 107, 113, -20, 13);
        Z(-4, 113, 116, -20, 13);
        Arch(-4, -20, 101, 6, 5.35f, true, Trim);
        foreach (int x in new[] { 0, 12 })
        {
            Column(x, -20, 110, 12.65f, 2.2f);
            Column(x, -20, 95, 18.7f, 1.9f);
            Beam("斜撑", new Vector3(x, -13, 110), new Vector3(x + 4, -7.5f, 110), 1.2f, 1.2f, Dark);
            Beam("斜撑", new Vector3(x, -13, 110), new Vector3(x - 4, -7.5f, 110), 1.2f, 1.2f, Dark);
        }
        for (int i = 0; i < 3; ++i)
        {
            float z = 95 + i * 7;
            Block("配重", 19, -14 + i * 2, z, 3, 3, 3, Dark);
            for (int j = 0; j < 13 - i * 2; ++j)
                Block("锁链", 19, -1.65f - .91f * j, z,
                    j % 2 == 0 ? .52f : .2f, 1.03f, j % 2 == 0 ? .2f : .52f, Trim, false);
            Block("束带", 19, -14.65f + i * 2, z, 3.12f, .28f, 3.12f, Trim);
        }
        Hearth(1, 3, -20, 101);
        Marker("Guard", 9, -20, 98);
        Marker("Guard", 14, -20, 103);
        LightAt(16, -13, 102, false, 19);
        LightAt(-3, -15, 101, true, 12);
    }

    private void SealChapel()
    {
        Zone("B4   锁链骑士礼堂  /  圣印");
        Slab(-26, -4, 90, 116, -20);
        Slab(-26, -4, 90, 116, -1, Dark);
        X(90, -26, -4, -20, 19);
        Z(-26, 90, 116, -20, 19);
        X(116, -26, -19, -20, 19);
        X(116, -13, -9, -20, 19);
        X(116, -9, -4, -20, 13);
        X(116, -19, -13, -11, 10);
        Arch(-16, -20, 116, 6, 5.6f);
        foreach (int z in new[] { 94, 102, 110 })
        {
            Arch(-25, -20, z, 6.4f, 9, true, Dark);
            Block("遗幡", -25.3f, -12, z, .12f, z == 102 ? 9 : 6, 3.8f, Red, false);
            Block("金线", -25.2f, -10, z, .16f, .18f, 3.8f, Trim, false);
        }
        for (int i = 0; i < 16; ++i)
        {
            float a = i * 22.5f * Mathf.Deg2Rad;
            Block("授印环", -16 + 7 * Mathf.Sin(a), -19.982f, 101 + 7 * Mathf.Cos(a),
                2.75f, .034f, i % 4 == 0 ? .8f : .19f, Trim, false)
                .transform.rotation = Quaternion.Euler(0, i * 22.5f, 0);
        }
        Marker("Knight", -16, -20, 101, 2.8f);
        Block("圣印座", -16, -19.32f, 110, 1.5f, 1.36f, 1.5f, Dark);
        Block("圣印盘", -16, -18.56f, 110, 2, .16f, 2, Trim);
        var parent = m_zone;
        m_seal = Group("H01  Seal", -16, -20, 110);
        m_zone = m_seal.transform;
        Branch(-16, -18.32f, 110, .58f);
        LightAt(-16, -17, 110, true, 14);
        m_zone = parent;
        m_north = Block("North lock", -16, -15.5f, 116, 6, 9, .34f, Shadow);
        LightAt(-17, -15.5f, 100, false, 20);
    }

    private void WellStairs()
    {
        Zone("B4N   井下双跑梯  /  上升 13 m");
        Stairs(-16, 116, -16, 129, -20, -13.5f, 6);
        Slab(-19, -3, 129, 134, -13.5f);
        Stairs(-6, 129, -6, 116, -13.5f, -7, 6);
        Z(-19, 116, 134, -20, 19);
        Z(-13, 116, 129, -20, 19);
        Z(-9, 116, 129, -20, 19);
        X(129, -13, -9, -13.5f, 12.5f);
        Z(-3, 116, 134, -20, 19);
        X(134, -19, -3, -13.5f, 12.5f);
        // 与广场枯井同轴。井口仅采光，避免从高廊跳关。
        Slab(-19, -3, 116, 123, -1, Dark);
        Slab(-19, -8, 123, 127, -1, Dark);
        Slab(-4, -3, 123, 127, -1, Dark);
        Slab(-19, -3, 127, 134, -1, Dark);
        X(123, -8, -4, -1.4f, .8f, Dark);
        X(127, -8, -4, -1.4f, .8f, Dark);
        Z(-8, 123, 127, -1.4f, .8f, Dark);
        Z(-4, 123, 127, -1.4f, .8f, Dark);
        LightAt(-16, -12, 126, true, 14);
        LightAt(-6, -7, 125, false, 18);
    }

    private void FuneralGallery()
    {
        Zone("B5   送葬高廊  /  回望篝火");
        Slab(-9, -3, 113, 116, -7);
        Slab(-9, 18, 107, 113, -7);
        Slab(12, 18, 113, 116, -7);
        Z(-9, 107, 116, -7, 1);
        Z(-3, 113, 116, -7, 1);
        X(113, -3, 12, -7, 1);
        Z(12, 113, 116, -7, 1);
        Z(18, 107, 116, -7, 1);
        X(107, -9, 3.5f, -7, .8f);
        X(107, 6.5f, 18, -7, .8f);
        for (int i = 0; i < 7; ++i)
        {
            float x = -8 + i * 4;
            Block("桥缝", x, -6.99f, 110, .12f, .018f, 6, Pale, false);
            Block("望柱", x, -6.28f, 107, .56f, 1.44f, .56f, Dark);
        }
        LightAt(-1, -4, 110, true, 12);
        LightAt(13, -4, 110, false, 14);

        Zone("C3   释放直梯  /  −7 ↔ −20 m");
        var parent = m_zone;
        m_grate = Group("Release from gallery", 5, -7, 107);
        m_zone = m_grate.transform;
        for (int i = -3; i <= 3; ++i)
            Block("铁闸", 5 + i * .45f, -5.7f, 107, .14f, 2.6f, .14f, Dark);
        Block("放梯把手", 5, -5.7f, 107.2f, .84f, .25f, .2f, Gold);
        m_zone = parent;
        m_ladder = Group("Ladder", 5, -20, 107);
        m_zone = m_ladder.transform;
        foreach (float x in new[] { 4.4f, 5.6f })
            Block("梯梁", x, -13.5f, 106.78f, .15f, 13, .15f, Trim);
        for (int i = 0; i < 37; ++i)
            Block("梯级", 5, -19.75f + .35f * i, 106.78f, 1.2f, .1f, .1f, Trim, false);
        m_ladder.SetActive(false);
        m_zone = parent;
        // 通过交互换层，放梯后也保留挡脚石。
        X(107, 3.5f, 6.5f, -7, .65f, Gold);

        Zone("C2   门广场出梯  /  上升 7 m");
        Stairs(15, 116, 15, 131, -7, 0, 6);
        X(116, 12, 18, -.6f, 1.75f, Dark);
        Z(12, 116, 131, -7, 8.15f, Dark);
        Z(18, 116, 131, -7, 8.15f, Dark);
        X(131, 12, 18, -7, 7, Dark);
        foreach (float x in new[] { 12, 18 })
        {
            Block("压顶", x, 1.18f, 123.5f, .62f, .18f, 15, Pale);
            Block("望柱", x, .93f, 130.74f, .82f, 1.86f, .82f, Wall);
        }
        LightAt(15, -3.5f, 118);
    }

    // 检查三条入庭路线、圣印门与放梯和回到地表的最后一跑。
    private static void CheckUnderground()
    {
        Walk(19.5f, 35, -20);
        Walk(18, 38, -20);
        Walk(18, 44, -20);
        Shot("valve", new Vector3(18, -17.65f, 40.5f), new Vector3(17, -15, 49));
        Require(Physics.Linecast(new Vector3(18, -18, 42), new Vector3(16, -18, 67), 1), "valve hides bell court");

        // 水渠下穿后，从东台返回入口。再上西梯横穿检修桥，从桥上回望刚经过的阀室。
        Walk(11, 46, -20);
        Walk(11, 56, -20);
        Walk(16, 58.5f, -20);
        Walk(16, 71, -20);
        Walk(9, 73, -20);
        Shot("bell", new Vector3(13, -17.1f, 72), new Vector3(4, -13.5f, 80));
        Walk(9, 77, -20);
        Walk(25, 77, -15);
        Walk(25, 62, -15);
        Walk(25, 46, -20);
        Walk(5, 46, -20);
        Walk(5, 62, -15);
        Walk(16, 62, -15);
        Shot("sluice", new Vector3(15, -12.6f, 60), new Vector3(11, -15, 53));
        Walk(25, 62, -15);
        Walk(-1, 62, -15);
        Walk(-1, 71, -15);
        Shot("west", new Vector3(.7f, -12.7f, 72), new Vector3(6, -16.5f, 79));
        Walk(-1.65f, 72, -15);
        Walk(-1.65f, 85, -20);
        Walk(7, 85, -20);
        Walk(7, 101, -20);
        Walk(5, 105.6f, -20);
        Use();
        Require(GameObject.Find("Release from gallery") != null, "C3 lower lock");
        Walk(5, 101, -20);
        Walk(-16, 101, -20);
        Walk(-16, 108.4f, -20);
        Require(GameObject.Find("North lock") != null, "seal lock");
        Use();
        Require(GameObject.Find("North lock") == null, "seal unlock");
        Walk(-13.5f, 108.4f, -20);
        Walk(-13.5f, 113, -20);
        Walk(-16, 113, -20);
        Walk(-16, 131, -13.5f);
        Walk(-6, 131, -13.5f);
        Walk(-6, 110, -7);
        Walk(5, 110, -7);
        Shot("gallery", new Vector3(2.5f, -4.9f, 107.25f), new Vector3(3, -19, 101));
        Walk(5, 108.5f, -7);
        Use();
        Use();
        Require(y < -19, "C3 descent");
        Use();
        Require(y > -8, "C3 ascent");
        Walk(5, 110, -7);
        Walk(15, 110, -7);
        Walk(15, 133);
    }
}
