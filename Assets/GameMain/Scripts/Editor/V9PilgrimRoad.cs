using UnityEngine;

public sealed partial class V9WhiteboxBuilder
{
    private GameObject m_churchDoor;

    // 碎石集中在断裂源附近，落地高度随块体大小变化，保持中间的行走线干净。
    private void Rubble(float x,float z,int count,float radius,float size)
    {
        var random=new System.Random((int)(x*1013+z*377));
        float Next()=> (float)random.NextDouble();
        for(int i=0;i<count;i++)
        {
            float a=Next()*6.283f,r=Next()*radius,s=size*(.25f+Next()*.75f)*(1-r/radius*.52f);
            var mesh=new Stone();
            mesh.Prism(s*1.4f,s,s*.93f,5,.58f,Next()*s*.35f);
            var pos=new Vector3(x+Mathf.Cos(a)*r,s*.24f,z+Mathf.Sin(a)*r);
            Build(mesh,"坠石",pos,i%4==0 ? Dark : i%3==1 ? Wall : Floor,s>.65f)
                .transform.rotation=Quaternion.Euler(Next()*38,Next()*180,Next()*28);
        }
    }

    private void Drape(float x,float y,float z,float w,float length)
    {
        Block("横杆",x,y,z,w+.65f,.17f,.25f,Trim,false);
        Block("绛色祭幡",x,y-length*.5f,z,w,length,.1f,Red,false);
        Block("织金边",x,y-length+.28f,z,w,.08f,.14f,Trim,false);
        for(int j=-2;j<=2;j++)
        {
            float d=w*(.66f-.21f*Mathf.Abs(j));
            Block("裂帛",x+j*w*.2f,y-length-d*.5f,z,w*.195f,d,.1f,Red,false);
        }
    }

    private void Nave()
    {
        Zone("S0  荒废教堂  /  庇护所 A");
        Slab(-12,12,0,38);
        X(0,-12,12,0,24);
        Block("主祭台",0,.61f,2.4f,7,1.22f,2.3f,Dark);
        Block("祭台顶",0,1.32f,2.4f,7.4f,.24f,2.6f,Pale);
        Branch(0,1.6f,.42f,2);
        Arch(0,0,.73f,12,10);
        LightAt(0,4,3,true,13);
        foreach(int k in new[]{-1,1})
        {
            float x=k*12;
            Z(x,0,27,0,5);
            Z(x,33,38,0,5);
            Z(x,0,38,5,1.4f,Dark);
            Z(x,0,38,14,2.2f);
            for(int i=0;i<5;i++)
            {
                float z=3+i*8;
                Block("窗间墙",x,10,z,.75f,8,4,Wall);
                if(i<4)
                {
                    Arch(x,6,z+4,3.5f,5.2f,true);
                    if(i!=2 || k>0) Block("窗棂",x,10,z+4,.28f,8,.26f,Dark,false);
                }
                Block("扶壁",k*12.9f,8,z,1.55f,16.1f,2.25f,Floor);
                if(k==1 && i==2) continue;
                Column(k*6.6f,0,z,16,1.46f);
                Beam("侧廊飞券",new Vector3(x,11,z),new Vector3(k*6.6f,16,z),.58f,.78f,Pale);
                if(i==4) continue;
                if(k<0 || i!=2)
                {
                    Rib(new Vector3(k*6.6f,10,z+4),4,.6f,1,Wall).transform.rotation=Quaternion.Euler(0,90,0);
                    Block("侧廊石顶",k*9.3f,16.25f,z+4,5.8f,.65f,8,Floor);
                }
                // 中殿东侧屋面落在第三跨内，只剩西侧坡面和两端完整跨。
                if((k<0 && i!=1) || i==0 || i==3)
                    Beam("铅瓦屋面",new Vector3(k*6.95f,17.7f,z+4),new Vector3(0,26.85f,z+4),.55f,8,Dark);
            }
            Block("纵向檐梁",k*6.6f,16.9f,19,1.52f,1.86f,38,Wall);
            Block("暗金檐线",k*6.6f,16,19,1.72f,.24f,38,Trim,false);
            for(int i=0;i<6;i++)
            {
                float z=12.8f+i*2.35f;
                if((k>0 && i>1 && i<5) || (k<0 && i>=4)) continue;
                Block("长椅",k*4.25f,.36f,z,3.1f,.72f,.56f,Dark);
                Block("椅背",k*4.25f,.9f,z-.25f,3.12f,.44f,.13f,Floor);
            }
            Block("中殿镶边",k*2.28f,.021f,19,.14f,.036f,38,Trim,false);
            X(38,k<0 ? -12 : 4.5f,k<0 ? -4.5f : 12,0,k<0?21:16);
            Drape(8.5f*k,14,37.53f,2.65f,8);
            Block("壁龛背衬",8.6f*k,7,38.23f,3.85f,12,.2f,Dark);
            Arch(8.6f*k,0,38.65f,4,10,false,Floor);
            Drape(8.6f*k,12,39.1f,2.1f,k<0?6:7);
            Block("侧翼基座",9*k,.67f,38.53f,6,1.34f,1.4f,Floor);
            Block("山墙挑檐",8.25f*k,k<0?20.8f:15.8f,38,8.1f,.84f,1.86f,Pale);
            Beam("山墙石缘",new Vector3(.1f*k,26.8f,38),new Vector3(6.1f*k,k<0?20.5f:17.2f,38),.85f,1.2f,Floor);
            Drape(k*5,16,1.2f,2.45f,9);
            Column(5.5f*k,0,38.8f,k<0?20:14,1.7f);
            Spire(k*5.5f,k<0?20:14,38.8f,2.2f,k<0?6:2);
        }
        for(int i=0;i<5;i++)
            if(i!=2) Rib(new Vector3(0,16,3+i*8),6.6f,.92f,1.25f,Pale);
        Rubble(-10,40,14,2.45f,1.34f);
        Rubble(9.6f,40,11,1.8f,1.05f);
        Block("脊梁",0,26.6f,19,.87f,.72f,38,Dark);
        Beam("倒塌的柱身",new Vector3(6.6f,.77f,20),new Vector3(4.2f,.94f,16.2f),1.5f,1.5f,Wall,true);
        Rubble(6.6f,19,17,3.6f,1.65f);
        Arch(0,0,38,9,9);
        X(38,-4.5f,4.5f,14.8f,1.6f);
        // 破损的圆窗保留放射状石格，返程从墓园就能认出教堂。
        var center=new Vector3(0,20.9f,38);
        Vector3 Rim(int i)=>center+new Vector3(Mathf.Cos(i*Mathf.PI/8),Mathf.Sin(i*Mathf.PI/8),0)*4.48f;
        for(int i=0;i<16;i++)
        {
            if(i==1 || i==2) continue;
            Beam("玫瑰窗外框",Rim(i),Rim(i+1),.44f,.68f,Pale);
            if(i%2==0) Beam("放射石格",center,Rim(i),.2f,.28f,Trim);
        }
        Block("花心",0,20.9f,38,1.86f,.68f,1.86f,Gold,false,PrimitiveType.Cylinder)
            .transform.rotation=Quaternion.Euler(90,0,0);
    }

    private void Mortuary()
    {
        Zone("C1  送葬室  /  冷光下的暗阶");
        // 教堂朝北。屏墙挡住由南而来的视线，回望时能看到斜开的石棺及其后的冷光。
        Z(9,24,29.1f,0,4.8f);
        Block("送葬壁龛",8.62f,1.7f,26.5f,.45f,3.4f,3.1f,Dark);
        Arch(12,0,30,5,3.2f,true);
        Slab(12,22,27,36);
        X(36,12,22,0,7); Z(22,27,36,0,7);
        X(27,12,13,0,7); X(27,17,22,0,7);
        X(27,13,17,4,3);
        Slab(12,19,27,36,7,Dark);
        Slab(19,22,27,31,7,Dark);
        Block("停灵石棺",15,.6f,34.5f,3.6f,1.2f,1.7f,Wall);
        Block("挪开的棺盖",15.9f,1.33f,34.25f,3.8f,.3f,1.95f,Pale)
            .transform.rotation=Quaternion.Euler(7,28,0);
        Rubble(20.5f,33.6f,12,2.1f,1.8f);
        Arch(15,0,27,3.72f,2.84f,false,Floor);
        for(int i=0;i<4;i++)
        {
            float x=11.25f+i*.26f,h=.33f+(i*7%3)*.17f;
            Block("短烛",x,h/2,32.55f,.14f,h,.14f,Pale,false);
            Block("烛芯",x,h+.09f,32.55f,.085f,.2f,.085f,Fire,false);
        }
        LightAt(11,1,32.5f,true,4);
        LightAt(14.5f,1.35f,28,false,9);
        Block("冷光落在门槛",15,.025f,27.25f,3.6f,.04f,.18f,Water,false);

        // 入口外露 4 米，四跑楼梯完全收在侧堂地基内。中央墙避开每次转弯的净宽。
        Z(13,13,27,-20,20);
        Z(21.5f,13,30,-20,20);
        X(13,13,21.5f,-20,20);
        X(30,13,17.5f,-20,20);
        X(30,17.5f,21.5f,-14.5f,14.5f);
        Z(17.25f,17,27,-20,20);
        // 入口后是一间完整的矮石室，南壁封住地平线，阶梯进入侧堂地基。
        X(13,13,21.5f,0,4.6f);
        Z(13,13,27,0,4.6f); Z(21.5f,13,27,0,4.6f);
        Z(17.25f,13,27,0,4.6f,Dark);
        Slab(13,21.5f,13,27,4.6f,Dark);
        Slab(13,21.5f,13,17,.08f,Dark);
        Arch(15,-2.2f,22,3.52f,3.4f,false,Dark);
        LightAt(15,-.6f,21,false,6);
        Slab(17,21.5f,17,27,.08f,Dark);
        for(int i=0;i<2;i++)
        {
            float y=-i*10;
            Stairs(15,27,15,17,y,y-5,4);
            Slab(13,21.5f,13,17,y-5);
            Stairs(19.5f,17,19.5f,27,y-5,y-10,4);
            Slab(13,21.5f,27,30,y-10);
            LightAt(15,y-3,15.5f,i!=0,10);
            LightAt(19.5f,y-8,28.6f,i==0,10);
        }
    }

    // 唱诗席先看见侧廊与篝火。下到火边，向右穿过柱列才读到中殿的尺度。
    private void Choir()
    {
        Zone("S0a  西唱诗席  /  +4.5 → 中殿");
        Slab(-12,-2,4,11,4.5f);
        Z(-2,4,11,4.5f,1.04f);
        X(4,-12,-2,4.5f,1.08f);
        X(11,-7.25f,-2,4.5f,1.08f);
        Stairs(-9.4f,11,-9.4f,21,4.5f,0,4.4f);
        StairRail(-7.25f,11,21,4.5f,0);
        Block("楼梯石基",-9.5f,2.06f,7.53f,4.95f,4.12f,7.06f,Floor);
        Column(-2.7f,0,5,4.05f,.85f);
        Column(-2.7f,0,10,4.05f,.85f);
        Block("席下承梁",-2.7f,3.81f,7.5f,1.2f,.57f,7,Floor);
        Block("唱诗席挑檐",-6.82f,4.17f,7.5f,10,.4f,7.4f,Trim,false);
        Block("唱诗席旧毯",-9.36f,4.52f,7.5f,2.75f,.034f,7,Red,false);
        foreach(int side in new[]{-1,1})
            Block("毯缘",-9.36f+side*1.23f,4.54f,7.5f,.073f,.018f,7,Trim,false);
        Drape(-6.5f,13.5f,18.16f,1.45f,6.7f);
        Block("烛台壁龛",-9.5f,4.8f,37.68f,4.4f,9.6f,.37f,Dark);
        Arch(-9.5f,0,37.27f,3.92f,5.5f);
        Drape(-9.5f,7.95f,36.76f,1.65f,4.38f);
        LightAt(-9.5f,2.78f,35.75f,true,7);
        Block("旧经架",-3.45f,5.1f,6.4f,1.65f,1.2f,.8f,Dark);
        LightAt(-3.7f,6.8f,6.5f,true,7);
        Arch(-9.38f,0,22,4,5.3f,false,Floor);
        Hearth(0,-10.09f,0,25.4f);
        // 悬挂的旧吊灯与散落的石鼓暗示曾经的中轴，保留横穿的净宽。
        for(int i=0;i<12;i++)
        {
            float a=i*30*Mathf.Deg2Rad;
            float x=2.6f*Mathf.Sin(a),z=18+2.6f*Mathf.Cos(a);
            Block("铜灯圈",x,7,z,1.43f,.29f,.22f,Trim,false).transform.rotation=Quaternion.Euler(0,i*30,0);
            if(i%3==0) Beam("吊索",new Vector3(x,7,z),new Vector3(0,12,18),.12f,.12f,Shadow);
            Block("烛火",x,7.4f,z,.16f,.62f,.16f,Fire,false);
        }
        Beam("吊索",new Vector3(0,12,18),new Vector3(0,26.5f,18),.19f,.19f,Shadow);
        LightAt(0,7,18,true,12);
    }

    private void StairRail(float x,float from,float to,float start,float end)
    {
        Vector3 a=new Vector3(x,start+.5f,from), b=new Vector3(x,end+.5f,to);
        Beam("斜栏板",a,b,.31f,1.26f,Floor,true);
        Beam("斜压顶",a+Vector3.up*.64f,b+Vector3.up*.64f,.43f,.14f,Pale);
    }

    private GameObject m_cloisterGate;

    private void PilgrimRoad()
    {
        Zone("S1  衣冠冢  /  西墓道与钟楼岔口");
        Slab(-17.5f,17.5f,38,66);
        X(38,-17.5f,-12,0,1.8f);
        X(38,12,17.5f,0,1.8f);
        Z(-17.5f,38,66,0,1.4f);
        Z(17.5f,38,53,0,1.2f);
        Z(17.5f,59,66,0,1.2f);
        // 旧大道中轴上的墓殿本身就是上层路面。两翼留下 6 米以上的墓道。
        Block("衣冠冢基座",0,1.12f,55.5f,14,2.24f,13,Dark);
        Block("祭墙",0,6.85f,55.5f,13.4f,9.3f,12.5f);
        Slab(-7,7,49,62,12,Pale);
        Block("长明龛",0,6.55f,49.09f,7.2f,8.7f,.35f,Shadow);
        Arch(0,2.1f,48.76f,5.7f,4.2f);
        Drape(0,9.7f,48.33f,2.6f,4.75f);
        Block("遗棺",0,1.26f,48.37f,5.7f,2.52f,2.08f,Floor);
        Block("遗棺盖",0,2.63f,48.35f,6.12f,.31f,2.43f,Pale);
        for(int i=-2;i<=2;i++)
        {
            float h=.48f-.11f*Mathf.Abs(i);
            Block("守墓烛",i*.7f,2.79f+h*.5f,47.68f,.16f,h,.16f,Fire,false);
        }
        LightAt(0,3.26f,47.19f,true,6);
        foreach(int k in new[]{-1,1})
        {
            float x=5.6f*k;
            Column(x,0,49,11.75f,1.4f);
            Spire(x,12,49.7f,1.75f,k<0?6:2.5f);
            for(int i=0;i<3;i++)
            {
                float z=50+i*5.4f;
                Column(6.94f*k,0,z,11.7f,1.23f);
                if(i<2) Arch(7*k,0,z+2.7f,4.4f,5,true,Floor);
            }
            for(int i=0;i<4;i++)
            {
                float z=43+i*6;
                if(k>0 && i>1) continue;
                Grave(k*15.35f,z,4-i*11);
                if(i==0 || k<0) Grave(k*15.25f,z+2.8f,i*4-12);
            }
            // 断开的旧路镶线在石棺前分开，引向两个不同的门洞。
            Block("朝圣旧纹",k*2.28f,.02f,42,.18f,.03f,8,Trim,false);
            Block("散水线",k*7,.02f,46,9.6f,.03f,.18f,Trim,false);
        }
        Arch(-11,0,53,5.25f,5.4f);
        Arch(-11,0,60,5.25f,5.4f,false,Floor);
        Marker("墓园守卫",-13,0,56);
        LightAt(-9,1.8f,59,true,7);
        Belfry();
        Cloister();
        Aqueduct();
        Breach();
    }

    private void Grave(float x,float z,float tilt)
    {
        Block("墓基",x,.17f,z,2.72f,.34f,1.85f,Floor);
        var stone=new Stone();
        stone.Prism(.54f,1.93f,1.38f,4,.82f);
        Build(stone,"蚀碑",new Vector3(x+Mathf.Sign(x)*.88f,1.15f,z),Wall,true)
            .transform.rotation=Quaternion.Euler(tilt,tilt/2,tilt*1.22f);
    }

    private void Belfry()
    {
        Zone("S1  哑钟楼  /  通往西侧飞桥");
        Slab(17.5f,21,49,59);
        Slab(21,29,49,53);
        Stairs(23,53,23,65,0,6,4);
        Slab(21,29,65,69,6);
        Stairs(27,65,27,53,6,12,4);
        Slab(25,29,49,53,12);
        Slab(18,25,49,60,12);
        X(49,17.5f,21,0,1.2f); X(59,17.5f,21,0,1.2f);
        Z(21,53,69,0,7.3f);
        X(49,21,29,0,13.2f); Z(29,49,69,0,13.2f);
        X(69,21,29,6,1.2f); X(53,25,29,0,12); Z(25,53,65,0,13);
        Z(18,49,52,12,1); Z(18,57,60,12,1); X(60,18,25,12,1);
        X(49,18,21,12,1);
        foreach(int k in new[]{-1,1})
        {
            Column(21.5f+2.8f*k,12,59,9,1.4f);
            Column(21.5f+2.8f*k,12,50,9,1.4f);
        }
        Block("钟楼横梁",21.5f,21,54.5f,7.8f,1,10,Wall);
        Spire(21.5f,21.5f,54.5f,9,13);
        var bell=new Stone(); bell.Prism(3.4f,3.2f,3.4f,12,.56f);
        Build(bell,"哑钟",new Vector3(21.5f,18.9f,54.5f),Trim,false);
        Pickup(20,12,57);
    }

    // 12 米的钟楼露台沿飞桥接入陵墓屋顶，回望南面时能认出教堂破窗。
    private void Cloister()
    {
        Zone("S1a  送钟桥  /  钟楼 → 陵墓屋顶");
        Slab(7,18,52,57,12);
        X(52,7,18,12,1.06f);
        X(57,7,18,12,1.06f);
        X(49,-7,7,12,1.1f);
        X(62,-7,-5.5f,12,1.1f); X(62,-.5f,7,12,1.1f);
        Z(-7,49,62,12,1.1f); Z(7,49,52,12,1.1f); Z(7,57,62,12,1.1f);
        foreach(float z in new[]{52,57})
        {
            Arch(12.5f,0,z,8.6f,4.4f,false,Wall);
            Block("拱上石梁",12.5f,11.35f,z,11,.68f,1.35f,Floor);
            for(int i=0;i<4;i++) Block("桥墩帽",8+i*3,13.03f,z,.73f,.44f,.79f,Pale);
        }
        // 地面上的断金线在屋面重新出现，指向朝北的残阶。
        for(int k=-1;k<=1;k+=2)
        {
            Block("屋脊金线",7.5f,12.022f,54.5f+k*1.65f,21,.04f,.13f,Trim,false);
            Block("梯口金线",-3+k*1.65f,12.024f,58.25f,.13f,.04f,7.5f,Trim,false);
        }
        for(int i=0;i<6;i++)
            Block("横贯桥面石缝",7.4f+i*1.96f,12.01f,54.5f,.063f,.019f,4.95f,Dark,false);
        Block("断钟座",3,12.7f,59,3.4f,1.4f,3.4f,Dark);
        Pickup(3,13.4f,59);
        Stairs(-3,62,-3,74,12,6,5);
        StairRail(-5.5f,62,74,12,6);
        StairRail(-.5f,62,74,12,6);
        // 门闩在北侧。玩家从下穿的拱桥头打开它之后，能从东侧快速返回教堂。
        Zone("S1b  墓园东扉  /  北面卸闩");
        X(62,7,9,0,7);
        X(62,15,17.5f,0,7);
        X(62,9,15,4.7f,2.3f);
        Arch(12,0,62,5.8f,4,false,Floor);
        m_cloisterGate=Group("Cemetery gate",12,0,62);
        var parent=m_zone;
        m_zone=m_cloisterGate.transform;
        for(int j=-5;j<=5;j++)
            Block("栅条",12+.54f*j,2.35f,62,.23f,4.7f,.34f,Shadow);
        Block("横闩",12,1.23f,62.29f,6.6f,.33f,.32f,Gold);
        Block("底槛",12,.21f,62,6,.42f,.5f,Dark);
        m_zone=parent;
        LightAt(12,2,63.6f,true,7);
    }

    private void Aqueduct()
    {
        Zone("S1c  断裂引水桥  /  桥下水庭");
        // 通道在同一地点上下交叉。西墓道从阶梯下方穿行，东侧悬崖沿旧引水渠向北折回。
        Slab(-17.5f,17.5f,66,74);
        Slab(8,17.5f,74,92);
        Slab(-17.5f,17.5f,92,98);
        Slab(-9,9,98,106);
        foreach(int k in new[]{-1,1})
        {
            Z(k*17.5f,66,98,0,1.33f,Floor);
            X(98,k<0?-17.5f:9,k<0?-9:17.5f,0,1.35f);
            Z(k*9,98,106,0,1.24f);
            Block("崖壁",k*16.7f,-4.5f,81,1.6f,9,30,Dark,false);
        }
        Block("古桥台",-4.75f,3,77,25.5f,6,6,Floor);
        Block("蓄水台",-.75f,3,86,17.5f,6,12,Floor);
        Block("西梯端墙",-16.25f,3,86,2.5f,6,12,Floor);
        // 横桥下拱口与第一眼能看到的蓝色溢流堰构成转向标记。
        foreach(float x in new[]{-5.5f,-.5f})
            Arch(x,0,68,5.8f,2.85f,true,Wall);
        Block("出水格栅",-11,2.45f,73.78f,6,4.9f,.52f,Dark);
        for(int i=0;i<6;i++) Block("淌水",-13.4f+.92f*i,1.53f,73.45f,.42f,3.06f,.12f,Water,false);
        Block("浅水渠",-.45f,.015f,72.8f,27.2f,.026f,1.68f,Water,false);
        Block("余水",14.92f,.016f,82.3f,1.85f,.026f,20.65f,Water,false);
        LightAt(-11,2.75f,72,false,10);
        LightAt(1,2.55f,71,false,8);
        for(int i=0;i<3;i++)
        {
            float z=76+i*6.55f;
            Column(16.25f,0,z,i==1?3:11,1.7f);
            if(i!=1) Rib(new Vector3(12,5,z),4.3f,.68f,1.05f,Wall);
            Block("墙垛",8.2f,5.5f,z,1.11f,11,1.62f,Wall);
        }
        Block("水塔斜撑",10.12f,5.3f,86,4.36f,10.6f,2.4f,Floor);
        Block("撑脚",10.35f,1,86,4.86f,2,2.85f,Dark);
        Rubble(15.76f,82.7f,11,1.4f,1.6f);
        Drape(4,12,73.23f,2.88f,6.8f);
        Marker("堰道守卫",10.5f,0,82);

        Zone("S1d  残堡屋脊  /  +6 西阶");
        // 旧水塔留一侧完整高墙，另一侧露出西阶。缺口从屋脊取景，低路到转角才看清城门。
        Block("残堡主体",3.65f,11.5f,82.7f,8.7f,11,17.4f);
        Block("破裂的塔芯",5.65f,19.35f,80,4.1f,4.7f,11,Floor);
        Block("倾斜石缘",1.6f,17.49f,79.8f,4.7f,1.3f,10,Pale)
            .transform.rotation=Quaternion.Euler(0,0,17);
        for(int i=0;i<3;i++)
        {
            float x=.9f+2.73f*i,h=i==2?3.7f:1.34f;
            Block("崩损垛口",x,17+h*.5f,75.7f,1.45f,h,1.68f,Floor);
            Block("水塔窄窗",x,14.1f,73.89f,.64f,3.12f,.34f,Shadow,false);
        }
        Block("石檐",3.65f,16.67f,73.94f,9.1f,.52f,1.16f,Pale,false);
        Block("旧束带",3.65f,11.5f,73.91f,8.96f,.48f,.95f,Floor,false);
        Column(.15f,6,74.77f,11.8f,1.15f);
        for(int j=0;j<4;j++)
            Block("残堡胸墙",-8.35f+j*2.2f,8.95f,80.83f,1.14f,j==1?.81f:1.43f,1.78f,Floor);
        Block("北垛基",-5.1f,7.32f,85.95f,8.8f,2.64f,12.1f,Dark);
        X(74,-17.5f,-5.5f,6,1.04f);
        Z(-17.5f,74,92,6,1.08f);
        X(80,-17.5f,-15,6,1.08f);
        X(92,-17.5f,-15,6,1.08f);
        // 西边的石阶藏在两座桥墩之间，南北两头都可进出。
        Stairs(-12.25f,80,-12.25f,92,6,0,5.5f);
        StairRail(-15,80,92,6,0);
        StairRail(-9.5f,80,92,6,0);
        Column(-15.85f,6,78.4f,6.2f,1.25f);
        Column(-9.1f,6,78.4f,9,1.25f);
        Rib(new Vector3(-12.48f,12,78.4f),3.38f,.74f,1,Floor);
        Arch(-12.25f,0,92,5.5f,5);
        Arch(12.15f,0,92,7.2f,6);
        Drape(-3,8.3f,92.4f,2.38f,5);
        Block("朝圣路遗石",.5f,.022f,95,28,.036f,.2f,Trim,false);
        for(int k=-1;k<=1;k+=2)
        {
            Column(6.9f*k,0,99,k<0?14:3.6f,1.9f);
            Block("旧礼道嵌条",k*3.55f,.025f,100.5f,.23f,.04f,11,Trim,false);
        }
    }

    private void Breach()
    {
        Zone("S1e  塌落的凯旋拱门  /  隔石望城");
        // 封路的是实心石块。中部保留低矮缺口，平视可见地面，略抬头即见金枝。
        X(105,-9,9,-.2f,1.46f,Floor);
        for(int k=-1;k<=1;k+=2)
        {
            float h=k<0 ? 20 : 9;
            Block("拱座",k*7,h/2,105,4,h,4,Wall);
            Block("拱座束带",k*7,h-.7f,105,4.8f,1.4f,4.8f,Pale);
            // 倾倒拱券的大块楔石，左高右低，避免对称的堆砌。
            var chunk=new Stone();
            chunk.Prism(4.6f,k<0?5.3f:3.87f,3.6f,5,.69f,-k*.64f);
            Build(chunk,"碎拱芯",new Vector3(k*4.68f,1.81f,104.25f),Floor,true)
                .transform.rotation=Quaternion.Euler(9,12,k*19);
            for(int j=0;j<(k<0?4:3);j++)
            {
                var rock=new Stone();
                rock.Prism(3.05f,2.08f,2.64f,5,.78f,.4f);
                Build(rock,"断拱楔石",new Vector3(k*(3.55f+j*.63f),1.1f+j*1.31f,102.9f+j*.34f),j%2==0?Wall:Floor,true)
                    .transform.rotation=Quaternion.Euler(j*19,23+j*27,k*(11+j*22));
            }
            Rubble(k*4.8f,103,24,3.6f,2.3f);
        }
        Beam("残拱",new Vector3(-6.8f,18,105),new Vector3(-3,22.2f,105),2.6f,4,Pale);
        Block("拱券残端",-3.2f,22.1f,105,2.8f,2.8f,4.12f,Floor)
            .transform.rotation=Quaternion.Euler(0,0,23);
        Rubble(1.88f,103.65f,8,1.48f,1.65f);
        Beam("坠落的门楣",new Vector3(-4,1.32f,104),new Vector3(4,.24f,104),1.26f,2.4f,Wall,true);
        Rubble(-2.3f,102.4f,12,2,1.18f);
        Rubble(3.2f,101.3f,8,1.8f,.85f);
    }

    private void Plaza()
    {
        Zone("S2  枯井广场  /  从断墙背面归来");
        Slab(-23,23,106,116);
        Slab(-23,12,116,123);
        Slab(-23,-8,123,127); Slab(-4,12,123,127);
        Slab(-23,12,127,131); Slab(18,23,116,131);
        Slab(-23,23,131,142);
        X(106,-18,-9,0,3); X(106,9,23,0,2);
        Z(-23,106,142,0,3); Z(23,106,142,0,3);
        for(int k=-1;k<=1;k+=2)
        {
            X(125+k*2,-8,-4,-.65f,1.68f,Dark);
            Z(-6+k*2,123,127,-.65f,1.68f,Dark);
            Block("仪仗线",k*2.6f,.02f,124,.14f,.03f,36,Trim,false);
            for(int i=0;i<4;i++)
            {
                float height=i==2 && k==1?4:13;
                Column(k*21,0,110+i*7,height,2);
                if(height>5) Spire(k*21,height,110+i*7,2.85f,5);
            }
        }
        for(int i=-4;i<=4;i++) Block("井口封栅",-6+i*.42f,.76f,125,.11f,.13f,4,Trim);
        LightAt(-6,-1,125,false,11);
        // 失首的石像，头冠已落到基座旁边。
        Block("圣者台座",-13,1.2f,115,7,2.4f,7,Dark);
        Block("台座挑檐",-13,2.55f,115,7.65f,.53f,7.65f,Pale);
        var robe=new Stone(); robe.Prism(5.8f,9,5.6f,8,.54f);
        Build(robe,"石像衣摆",new Vector3(-13,7.3f,115),Wall,true);
        Block("残肩",-13,12.1f,115,5,1.9f,3.5f,Wall);
        Block("头冠",-9.2f,1.45f,110.1f,3.5f,3.1f,3.5f,Pale,true,PrimitiveType.Cylinder)
            .transform.rotation=Quaternion.Euler(63,20,9);
        Rubble(-10,112,10,3,1.3f);
        Marker("守门者",3,0,133,2.5f);
        Marker("巡行者",-1,0,113);

        Zone("捷径 B  /  西侧列廊");
        Slab(-23,-18,27,106);
        Slab(-18,-12,27,33);
        Z(-23,27,106,0,1.45f);
        Z(-18,33,106,0,3.2f);
        X(27,-23,-12,0,3); X(33,-18,-12,0,3);
        for(int i=0;i<9;i++)
        {
            Arch(-20.5f,0,33+8*i,4,4.5f);
            if(i%2==0) Slab(-23,-18,33+8*i,41+8*i,8,Dark);
        }
        Arch(-20.5f,0,106,4,4.4f);
        m_side=Group("Shortcut B",-20.5f,0,106);
        var keep=m_zone;
        m_zone=m_side.transform;
        Block("横闩",-20.5f,1.5f,106.35f,4.5f,.32f,.45f,Gold);
        Block("门扇",-20.5f,2.3f,106,5,4.6f,.48f,Dark);
        m_zone=keep;
        m_churchDoor=Group("West door",-12,0,30);
        m_zone=m_churchDoor.transform;
        Block("西门",-12,2.5f,30,.45f,5,6,Shadow);
        Block("锁链",-11.68f,1.85f,30,.18f,.14f,5.94f,Trim);
        m_zone=keep;
    }

    private void Horizon()
    {
        Zone("BG  断崖与旧城  /  远景");
        foreach(int k in new[]{-1,1})
        for(int i=0;i<12;i++)
        {
            float z=i*13,x=k*(42+i*17%23),h=10+(i*11+7*k)%22;
            var cliff=new Stone();
            cliff.Prism(31,h+40,29,7,.57f,k*2.9f);
            Build(cliff,"远崖",new Vector3(x,h*.5f-20,z),Dark,false)
                .transform.rotation=Quaternion.Euler(5*k,i*13,0);
            if(i%3!=1) continue;
            Block("山城",x,h+6,z,11,17,10,Floor,false);
            Column(x,h+14,z,9,5.6f);
            Spire(x,h+23,z,8.2f,18);
        }
        for(int i=-4;i<=4;i++)
        {
            float h=26+Mathf.Abs(i*11%21);
            Block("旧修院",i*15,h/2-9,-28,16,h+18,23,Dark,false);
            if(i%2==0) Spire(i*15,h,-28,15,19);
        }
        Block("深谷",0,-34,103,420,3,420,Shadow,false);
    }
}
