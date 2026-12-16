using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>关卡 01 的可编辑白模。平面参数按 V8 的 X、Z 读图，Y 始终表示脚底标高。</summary>
public sealed class V8WhiteboxBuilder
{
    private const string PathName = "Assets/GameMain/Scenes/Level01_V8.unity";
    private const int Floor = 0, Wall = 1, Pale = 2, Dark = 3, Gold = 4, Red = 5, Water = 6, Fire = 7;
    private readonly Material[] m_mat = new Material[8];
    private Transform m_zone;
    private GameObject m_seal, m_north, m_gate, m_side, m_grate, m_ladder;
    private readonly Transform[] m_fires = new Transform[3];

    [MenuItem("ACDemo/Level/V8/Create new whitebox copy")]
    public static void Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var kit = new V8WhiteboxBuilder();
        kit.Setup();
        kit.Church();
        kit.Crypt();
        kit.Atrium();
        kit.Gallery();
        kit.Plaza();
        kit.Finale();
        kit.Rim();
        kit.Player();
        var path = AssetDatabase.GenerateUniqueAssetPath(PathName);
        if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException(path);
        Debug.Log("V8 saved " + path + " / renderers " + Object.FindObjectsOfType<Renderer>().Length);
        if (SceneView.lastActiveSceneView != null)
            SceneView.lastActiveSceneView.LookAt(new Vector3(36,-4,35), Quaternion.Euler(53,18,0), 54);
    }

    private void Setup()
    {
        string[] colors = { "A2A5A5", "BEBDB6", "E8E2D3", "515D68", "E4AD55", "984745", "508D99", "FF9837" };
        string[] names = { "Paving", "Limestone", "Chalk", "Ash", "Branch", "Oxblood", "Well", "Ember" };
        const string folder = "Assets/GameMain/Art/Blockout/V8";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/GameMain/Art/Blockout", "V8");
        for (int i = 0; i < names.Length; i++)
        {
            string path = folder + "/" + names[i] + ".mat";
            m_mat[i] = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m_mat[i]) continue;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            ColorUtility.TryParseHtmlString("#" + colors[i], out Color c);
            mat.SetColor("_BaseColor", c);
            mat.SetFloat("_Smoothness", i == Water ? .72f : .14f);
            if (i == Gold || i == Fire || i == Water)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", c.linear * (i == Fire ? 2.2f : .38f));
            }
            AssetDatabase.CreateAsset(mat, path);
            m_mat[i] = mat;
        }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.79f,.85f,.95f);
        RenderSettings.ambientEquatorColor = new Color(.63f,.68f,.76f);
        RenderSettings.ambientGroundColor = new Color(.51f,.46f,.43f);
        var sun = new GameObject("Winter sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(47,-35,0);
        sun.color = new Color(1,.92f,.79f);
        sun.shadows = LightShadows.Soft;
        sun.intensity = 1.35f;
        RenderSettings.sun = sun;
    }

    private void Zone(string name) => m_zone = new GameObject(name).transform;

    private GameObject Group(string name, float x, float y, float z)
    {
        var g = new GameObject(name);
        g.transform.SetParent(m_zone);
        g.transform.position = new Vector3(x,y,z);
        return g;
    }

    private GameObject Block(string name, float x, float y, float z, float w, float h, float d,
        int mat = Wall, bool solid = true, PrimitiveType shape = PrimitiveType.Cube)
    {
        var o = GameObject.CreatePrimitive(shape);
        o.name = name;
        o.transform.SetParent(m_zone);
        o.transform.position = new Vector3(x,y,z);
        o.transform.localScale = new Vector3(w,shape == PrimitiveType.Cylinder ? h/2 : h,d);
        o.GetComponent<Renderer>().sharedMaterial = m_mat[mat];
        if (!solid) Object.DestroyImmediate(o.GetComponent<Collider>());
        return o;
    }

    private void Slab(float l,float r,float s,float n,float y=0,int mat=Floor) =>
        Block("Deck", (l+r)/2,y-.18f,(s+n)/2,r-l,.36f,n-s,mat);
    private void X(float z,float l,float r,float y=0,float h=4,int mat=Wall) =>
        Block("Wall X",(l+r)/2,y+h/2,z,r-l,h,.4f,mat);
    private void Z(float x,float s,float n,float y=0,float h=4,int mat=Wall) =>
        Block("Wall Z",x,y+h/2,(s+n)/2,.4f,h,n-s,mat);

    private void Beam(string name, Vector3 a, Vector3 b, float width, float depth, int mat, bool solid=false)
    {
        var o = Block(name,0,0,0,width,(b-a).magnitude,depth,mat,solid);
        o.transform.SetPositionAndRotation((a+b)/2,Quaternion.FromToRotation(Vector3.up,b-a));
    }

    private void Column(float x,float y,float z,float h,float w=1.2f)
    {
        Block("Plinth",x,y+.22f,z,w+.35f,.44f,w+.35f,Dark);
        Block("Shaft",x,y+h/2,z,w,h-.7f,w,Wall,true,PrimitiveType.Cylinder);
        Block("Capital",x,y+h-.34f,z,w+.46f,.68f,w+.46f,Pale);
        Block("Band",x,y+h-.8f,z,w+.08f,.18f,w+.08f,Dark,false);
    }

    private void Arch(float x,float y,float z,float width,float clear,bool east=false,int mat=Pale)
    {
        var saved = m_zone;
        m_zone = Group("Pointed arch",x,y,z).transform;
        float a = width/2+.27f;
        foreach (int k in new[]{-1,1})
        {
            Block("Pier",x+k*a,y+clear/2,z,.54f,clear,.82f,mat);
            Block("Impost",x+k*a,y+clear,z,.75f,.28f,1,Dark);
            var p = new Vector3(x+k*a,y+clear,z);
            var q = new Vector3(x+k*a*.67f,y+clear+a*.67f,z);
            Beam("Rib",p,q,.48f,.8f,mat);
            Beam("Rib",q,new Vector3(x,y+clear+a*1.18f,z),.48f,.8f,mat);
        }
        if(east) m_zone.rotation = Quaternion.Euler(0,90,0);
        m_zone = saved;
    }

    // 踏面只负责外观。连续斜坡的上表面严格连接两端平台，避免相机逐级抖动。
    private void Stairs(float x,float z,float endX,float endZ,float y,float top,float width)
    {
        var saved = m_zone;
        m_zone = Group("Stair " + y + " to " + top,x,y,z).transform;
        Vector3 run = new Vector3(endX-x,0,endZ-z);
        float length = run.magnitude, rise = top-y;
        int count = Mathf.CeilToInt(Mathf.Abs(rise)/.2f);
        for (int i=0;i<count;i++)
        {
            float u = (i+.5f)/count;
            var p = new Vector3(x,y+rise*u-.14f,z) + run*u;
            Block("Tread",p.x,p.y,p.z,width,.28f,length/count,i%5==0 ? Wall : Floor,false)
                .transform.rotation = Quaternion.LookRotation(run);
        }
        Vector3 delta = run + Vector3.up*rise;
        var ramp = new GameObject("Slope collision");
        ramp.transform.SetParent(m_zone);
        ramp.transform.SetPositionAndRotation(m_zone.position + delta/2,Quaternion.LookRotation(delta));
        var box = ramp.AddComponent<BoxCollider>();
        box.size = new Vector3(width,.25f,delta.magnitude);
        box.center = Vector3.down*.125f;
        m_zone = saved;
    }

    private void LightAt(float x,float y,float z,bool warm=true,float range=9)
    {
        var b = Group(warm ? "Amber" : "Shaft light",x,y,z).AddComponent<Light>();
        b.type = LightType.Point;
        b.color = warm ? new Color(1,.55f,.22f) : new Color(.42f,.8f,1);
        b.intensity = 3;
        b.range = range;
    }

    private void Hearth(int i,float x,float y,float z)
    {
        var parent = m_zone;
        m_zone = m_fires[i] = Group("Fire " + "ABC"[i],x,y,z).transform;
        Block("Ash",x,y+.13f,z,1.35f,.26f,1.35f,Dark,false,PrimitiveType.Cylinder);
        for(int s=-1;s<=1;s++)
            Block("Fire",x+s*.23f,y+.61f,z,.25f,s==0?1.24f:.7f,.25f,Fire,false,PrimitiveType.Capsule)
                .transform.rotation = Quaternion.Euler(0,0,-s*21);
        LightAt(x,y+1.5f,z);
        m_zone = parent;
    }

    private void Branch(float x,float y,float z,float scale)
    {
        var parent = m_zone;
        m_zone = Group("H01  •  Gilt bough",x,y,z).transform;
        Vector3 P(float u,float v) => new Vector3(x+u*scale,y+v*scale,z);
        Beam("Stem",P(0,0),P(0,3.5f),.25f*scale,.28f*scale,Gold);
        foreach (int k in new[]{-1,1})
        {
            Beam("Fork",P(0,.6f),P(k*2,2),.21f*scale,.27f*scale,Gold);
            Beam("Fork",P(k*2,2),P(k*3.4f,2.35f),.17f*scale,.24f*scale,Gold);
            Beam("Bud",P(k*2,2),P(k*2.35f,3.15f),.14f*scale,.2f*scale,Gold);
            Beam("Bud",P(0,2.1f),P(k*.95f,3.6f),.17f*scale,.23f*scale,Gold);
        }
        m_zone = parent;
    }

    private void Marker(string name,float x,float y,float z,float h=1.85f,int mat=Red)
    {
        // 纯体量标记不干扰走位和镜头。
        Block(name,x,y+.405f*h,z,.34f*h,.81f*h,.34f*h,mat,false,PrimitiveType.Cylinder);
        Block(name+" head",x,y+.91f*h,z,.21f*h,.21f*h,.21f*h,mat,false,PrimitiveType.Sphere);
    }

    private void Pickup(float x,float y,float z) =>
        Block("Pickup",x,y+.75f,z,.44f,.44f,.44f,Gold,false).transform.rotation=Quaternion.Euler(45,0,45);

    private void Church()
    {
        Zone("S0   荒废教堂  /  A");
        Slab(4,18,0,14);
        X(0,4,18,0,9); Z(4,0,14,0,8);
        Z(18,0,10,0,7); Z(18,13.5f,14,0,7);
        X(14,4,9,0,7); X(14,13,18,0,7);
        Arch(11,0,14,4,4.4f);
        Arch(18,0,11.75f,3.5f,3.6f,true);
        foreach(int k in new[]{-1,1})
        {
            for(int j=0;j<4;j++)
            {
                float z = 3.4f+1.8f*j;
                Block("Bench",11+k*4.1f,.31f,z,3.2f,.62f,.52f,Dark);
                Block("Back",11+k*4.1f,.78f,z-.21f,3.2f,.44f,.12f,Wall);
            }
            for(int j=0;j<3;j++)
            {
                float z=1.2f+4.5f*j;
                Column(11+k*6.1f,0,z,8,.85f);
                Beam("Ruin rafter",new Vector3(11+k*6.1f,8,z),new Vector3(11+k*.7f,11,z),.46f,.6f,Dark);
            }
            Block("Aisle edge",11+k*1.68f,.012f,7,.085f,.024f,14,Gold,false);
        }
        Hearth(0,7,0,11);
        Slab(9,13,14,16); Z(9,14,16,0,1); Z(13,14,16,0,1);

        Zone("S1   墓园  /  钟楼  /  断墙");
        // C1 地面开槽，东侧下潜，入口朝断墙回程。
        Slab(6,23,20.5f,28); Slab(6,23,16,17.5f);
        Slab(6,9,17.5f,20.5f); Slab(16,23,17.5f,20.5f);
        X(16,6,9,0,1); X(16,13,23,0,1);
        Z(6,16,28,0,1.4f); X(28,10,23,0,1.5f);
        X(17.5f,9,16,0,1); X(20.5f,9,16,0,1); Z(9,17.5f,20.5f,0,1);
        for(int j=0;j<3;j++)
        foreach(float x in new[]{7.05f,9.45f,19.55f,21.65f})
        {
            float z=21.55f+2.65f*j, h=1+.22f*j;
            Block("H07 grave",x,h/2,z,.9f,h,.33f,Wall).transform.rotation=Quaternion.Euler(0,0,j*6-6);
            Block("Cap",x,h,z,.76f,.3f,.36f,Pale,false);
        }
        Marker("Guard",15,0,24);
        Slab(23,39,17,26); X(17,23,39,0,1.3f); X(26,23,39,0,1.3f);
        X(21,23,35,0,1.8f); Z(39,17,26,0,1.25f);
        Z(39,17,22,1.25f,3); Z(39,25.5f,26,1.25f,2.3f);
        for(int j=0;j<3;j++)
            Block("Breach",38.3f,.46f,20+j*.65f,1.4f,.92f,.8f,Dark).transform.rotation=Quaternion.Euler(0,j*23,0);
        LightAt(16,1,19,false);
        // 钟楼两跑以独立底台接入，靠北平台折回。
        Slab(3,10,28,30); Stairs(7.9f,30,7.9f,37,0,4,3.6f);
        Slab(3,10,37,40,4); Stairs(4.7f,37,4.7f,30,4,8,3.2f);
        Slab(3,10,27,30,8);
        Z(3,27,40,0,10); Z(10,30,40,0,7); X(40,3,10,0,10);
        X(27,3,10,8,1); Z(10,27,30,8,1); X(30,6.4f,10,8,1);
        for(int i=0;i<2;i++) Column(3.65f+i*5.7f,8,27.65f,5,.7f);
        Block("Bell",6.5f,11.8f,28.7f,1.45f,1.65f,1.45f,Gold,false,PrimitiveType.Cylinder);
        Block("Belfry",6.5f,13,29,7,.45f,4.5f,Dark);
        Pickup(7,8,28.4f);
    }

    private void Crypt()
    {
        Zone("C1   前庭折返梯  /  −12");
        Stairs(16,19,9,19,0,-4,3);
        Slab(6,9,14.5f,20.5f,-4);
        Stairs(9,16,16,16,-4,-8,3);
        Slab(16,19,14.5f,20.5f,-8);
        Stairs(16,19,9,19,-8,-12,3);
        Z(6,14.5f,20.5f,-12,12); X(14.5f,6,19,-12,11.5f);
        X(17.5f,9,16,-11.9f,11.5f);
        X(20.5f,6,16,-7,6.6f); Z(19,14.5f,20.5f,-12,10);
        X(20.5f,9,19,-11.9f,4.9f); Z(16,17.5f,20.5f,-5,4.5f);
        LightAt(7.5f,-2.1f,18,false); LightAt(17.5f,-6.1f,16);
        Zone("B0   地窖");
        Slab(6,22,14.5f,26,-12);
        Z(6,20.5f,26,-12,8); X(26,6,22,-12,8); Z(22,14.5f,19,-12,8);
        X(14.5f,19,22,-12,8); Z(9,14.5f,17.5f,-12,7.6f);
        Slab(6,22,20.6f,26,-5);
        Arch(21.9f,-12,22,5,3.6f,true);
        LightAt(10,-9.6f,23,false);
        Marker("Guard",18,-12,23);

        Zone("B1   蓄水回廊  /  维修道  /  溺者小室");
        Slab(22,42,19,25,-12);
        Block("Water channel",32,-11.975f,20.1f,20,.03f,2,Water,false);
        X(19,22,33,-12,8); X(19,39,42,-12,8);
        X(25,22,26,-12,8); X(25,30,42,-12,8);
        Slab(22,42,19,25,-4);
        for(int x=25;x<42;x+=5) Arch(x,-12,22,5.3f,3.5f,true);
        Slab(33,39,13,19,-12); X(13,33,39,-12,6);
        Z(33,13,19,-12,6); Z(39,13,19,-12,6); Slab(33,39,13,19,-6);
        Pickup(37,-12,15); LightAt(36,-9,16,false);
        Marker("Guard",25,-12,23); Marker("Guard",40,-12,21);
        Slab(26,32,25,29,-12); Z(26,25,29,-12,9); X(29,26,42,-12,9);
        Stairs(32,27,39,27,-12,-8,4); Slab(39,42,25,29,-8);
        Slab(26,42,25,29,-2);
        LightAt(29,-10,27); LightAt(37,-9,21,false);
    }

    private void Arena(float x,float z,float y,float size,float cut,float height,bool underground)
    {
        float a=size/2, b=a-cut;
        Slab(x-a,x+a,z-a,z+a,y);
        foreach(int k in new[]{-1,1})
        {
            if (underground && k>0)
            {
                Z(x+a,z-b,z-4,y,height);
                Z(x+a,z,z+b,y,height);
                Z(x+a,z-4,z,y+6,height-6);
            }
            else Z(x+k*a,z-b,z+b,y,height);
            foreach(int j in new[]{-1,1})
            {
                Block("Chamfer",x+k*(a+b)/2,y+height/2,z+j*(a+b)/2,cut*1.4143f,height,.54f,Wall)
                    .transform.rotation=Quaternion.Euler(0,k*j*45,0);
                if (j<0 || underground)
                    X(z+j*a,x+k*2.5f-(k<0?b-2.5f:0),x+k*2.5f+(k>0?b-2.5f:0),y,height);
            }
        }
        if(!underground) X(z+a,x-b,x+b,y,height);
        else X(z-a,x-2.5f,x+2.5f,y,height);
        for(int i=0;i<24;i++)
        {
            float t=Mathf.PI*i/12;
            Block("Inlay",x+Mathf.Sin(t)*b,y+.014f,z+Mathf.Cos(t)*b,b*.265f,.022f,.11f,Gold,false)
                .transform.rotation=Quaternion.Euler(0,i*15,0);
        }
    }

    private void Atrium()
    {
        Zone("B2   破碎中庭  /  20×22");
        Slab(42,62,19,41,-12);
        X(19,42,62,-12,11.5f); Z(62,19,41,-12,7.4f);
        // 井道上半段外扩 0.5 m，让 C2 外圈不穿进中庭东墙。
        Z(62,26.5f,41,-4.6f,4.1f);
        Z(62,19,19.5f,-4.6f,4.1f);
        Z(42,29,33,-12,7); Z(42,37,41,-12,7);
        X(41,42,62,-12,7);
        Z(42,37,41,-5,4.5f);
        Slab(42,47,25,38,-8);
        Stairs(54,35,47,35,-12,-8,4);
        Stairs(42,35,35,35,-8,-12,4);
        X(33,46.3f,47,-8,1); X(38,42,47,-8,1); Z(47,25,33,-8,.9f);
        X(25,42,47,-8,.9f);
        Arch(42,-8,35,4,2.8f,true);
        foreach(int x in new[]{49,59})
        foreach(int z in new[]{24,39}) Column(x,-12,z,7.5f);
        Block("H02  /  Fallen saint",53,-10.8f,29,2.3f,2.1f,6.5f,Pale)
            .transform.rotation=Quaternion.Euler(8,37,0);
        Block("H02  /  Head",50,-11,26,1.9f,2,1.9f,Wall,true,PrimitiveType.Sphere);
        Beam("Fold",new Vector3(51,-10,27),new Vector3(55,-9.25f,31.6f),.8f,.85f,Wall);
        Beam("Broken hand",new Vector3(50.7f,-10.4f,28.6f),new Vector3(49,-11.38f,30),.75f,.82f,Pale);
        Block("Cracked base",55,-11.5f,31,3,1,3,Dark);
        Marker("Guard",52,-12,24); Marker("Guard",58,-12,31);
        Marker("Archer",45.7f,-8,31,1.85f,Red);
        LightAt(49,-6,21,false,15); LightAt(46,-6,34);
        // 中庭高处只做未被地表和桥覆盖的顶板。井光与 C2 井道互相独立。
        Slab(42,54,31,41,-.45f,Dark);
        Slab(59,62,31,41,-.45f,Dark);
        X(41,58.4f,62,-5,4.5f);

        Zone("B3   锁链大厅  /  B");
        Slab(25,42,30,46,-12);
        X(30,25,42,-12,11.5f); X(46,25,42,-12,11.5f);
        Z(25,30,34,-12,11.5f); Z(25,38,46,-12,7.5f);
        Z(25,38,40.7f,-4.5f,4); Z(25,45.3f,46,-4.5f,4);
        Z(42,41,46,-12,7);
        foreach(int x in new[]{26,38})
        foreach(int z in new[]{31,40})
        {
            Column(x,-12,z,8);
            float u=x==26?x+1.5f:x-1.5f;
            for(int i=0;i<11;i++)
                Block("Chain",u,-4.32f-i*.55f,z,i%2==0?.36f:.14f,.63f,i%2==0?.14f:.36f,Dark,false);
        }
        Hearth(1,29,-12,36.7f);
        Marker("Guard",31,-12,34); Marker("Guard",35,-12,32); Marker("Guard",36,-12,39);
        Slab(22,25,34,38,-12); X(34,22,25,-12,6); X(38,22,25,-12,6);
        Arch(23.5f,-12,36,4,3.8f,true,Gold);
        Block("Fog threshold",23.5f,-11.98f,36,1,.04f,4,Pale,false);
        Slab(22,42,30,46,-.5f,Dark);

        Zone("B4   锁链骑士  /  18×18");
        Arena(13,38,-12,18,4,7.5f,true);
        Marker("Knight",13,-12,38,2.6f);
        m_seal=Group("H01  Seal",16,-12,40);
        var keep = m_zone; m_zone=m_seal.transform;
        Block("Pedestal",16,-11.52f,40,1,.96f,1,Dark);
        Branch(16,-10.85f,40,.35f);
        LightAt(16,-9,40);
        m_zone=keep;
        m_north=Block("North lock",13,-9.8f,47,5,4.4f,.38f,Dark);
        Slab(4,22,29,47,-.52f,Dark);
        Arch(13,-12,47,4,4);
        LightAt(9,-7,36,false,14);

        Zone("B4N   北梯  /  +8");
        Stairs(13,47,13,54,-12,-8,4);
        Slab(11,23,54,57.5f,-8); Stairs(21,54,21,47,-8,-4,4);
        Z(11,47,57.5f,-12,11.5f); Z(23,47,57.5f,-12,11.5f);
        Z(15,47,54,-12,10); Z(19,47,54,-12,10);
        X(57.5f,11,23,-12,11.5f); X(54,15,19,-12,6);
        Slab(11,23,47,57.5f,-.4f,Dark); LightAt(17,-5.8f,55);
    }

    private void Gallery()
    {
        Zone("B5   送葬高廊  /  −4");
        Slab(19,23,45,47,-4); Slab(19,58,41,45,-4);
        Slab(54,58,26.5f,41,-4); Slab(58,62.5f,26.5f,29.5f,-4);
        X(45.2f,23,58.2f,-4,1.15f);
        Z(18.8f,41,47,-4,1.18f); Z(23.2f,45,47,-4,1.1f);
        X(40.8f,19,25,-4,1.12f); X(40.8f,25,32.5f,-4,.5f);
        X(40.8f,35.5f,54,-4,.68f);
        Z(53.8f,26.5f,41,-4,.75f); Z(58.2f,29.5f,45,-4,1.12f);
        X(29.7f,58,62.5f,-4,1); Z(62.7f,26.5f,29.5f,-4,1);
        for(int i=0;i<8;i++)
        {
            float x=22.5f+4*i;
            Block("Inlaid joint",x,-3.99f,43,.09f,.018f,4,Pale,false);
            Block("Pier cap",x,-3.3f,45.15f,.5f,1.4f,.5f,Pale);
        }
        LightAt(30,-2,43); LightAt(56,-2,31);
        Slab(19,22,41,47,-.38f,Dark);
        Slab(42,59,41,46,-.43f,Dark);
        Slab(54,59,31,41,-.43f,Dark);

        Zone("C3   (34,41)  /  放梯");
        m_grate=Group("Release from gallery",34,-4,41);
        var keep=m_zone;
        m_zone=m_grate.transform;
        for(int i=-3;i<=3;i++) Block("Grate",34+i*.45f,-2.6f,41,.16f,2.8f,.2f,Dark);
        Block("Release",34,-2.6f,41.2f,.8f,.22f,.18f,Gold,false);
        m_zone=keep;
        m_ladder=Group("Ladder",34,-12,41);
        m_zone=m_ladder.transform;
        for(int i=-1;i<=1;i+=2) Block("Rail",34+i*.6f,-8,40.8f,.13f,8,.13f,Gold);
        for(int i=0;i<23;i++) Block("Rung",34,-11.75f+i*.34f,40.8f,1.2f,.09f,.1f,Dark,false);
        m_zone=keep;
        m_ladder.SetActive(false);
        // 允许看向下方，梯口交互用 E，避免误坠。
        Block("Ladder lip",34,-3.64f,40.9f,3,.72f,.18f,Gold);

        Zone("C2   (59,23)  /  螺旋梯");
        Block("Spindle",59,-2.2f,23,1.32f,5.4f,1.32f,Dark,true,PrimitiveType.Cylinder);
        for(int i=0;i<20;i++)
        {
            float a=(90-(i+.5f)*13.5f)*Mathf.Deg2Rad;
            // 扇形踏步分为三圈，控制内圈相邻踏步的重叠量。
            for(int band=0;band<3;band++)
            {
                float radius=1.12f+.93f*band;
                Block("Spiral",59+radius*Mathf.Cos(a),-4+(i+1)*.2f-.16f,23+radius*Mathf.Sin(a),
                    .93f,.32f,(radius+.47f)*.24f,band==0?Wall:Floor)
                    .transform.rotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);
            }
        }
        X(19.5f,55.5f,62.5f,-4.6f,5.6f); Z(62.5f,19.5f,26.5f,-4.6f,5.6f);
        Z(55.5f,19.5f,26.5f,-5,5);
        X(26.5f,55.5f,57.5f,-4.5f,5.5f);
        Z(55.5f,19.5f,21.5f,0,1); Z(55.5f,24.5f,26.5f,0,1);
        X(26.5f,57.5f,62.5f,0,1);
        LightAt(58,1,24);
        // 底层封边，避免在梯道内圈和平台之间跌入中庭。
        Slab(55.5f,62.5f,19.5f,26.5f,-4.08f,Dark);
        X(26.5f,60.65f,62.5f,-4,4);
    }

    private void Plaza()
    {
        Zone("Shortcut B   (41,15)  /  广场侧开");
        Slab(18,43,10,13.5f); Slab(39,43,13.5f,15);
        X(10,18,43,0,2.2f); X(13.5f,18,39,0,2.2f); Z(43,10,15,0,3);
        Z(39,13.5f,17,0,2.2f);
        m_side=Group("Shortcut B",41,0,15);
        var keep=m_zone;
        m_zone=m_side.transform;
        Block("Leaf",41,2,15,4,4,.34f,Dark);
        Block("Bar",41,1.6f,15.2f,3.8f,.22f,.16f,Gold);
        m_zone=keep;
        Arch(41,0,15,4,3.7f);

        Zone("S2   门广场  /  井 (48,20)");
        Slab(39,63,15,18.8f);
        Slab(39,46.8f,18.8f,21.2f); Slab(49.2f,55.5f,18.8f,21.2f);
        Slab(39,55.5f,21.2f,26.5f); Slab(39,63,26.5f,31);
        Slab(55.5f,63,18.8f,19.5f); Slab(62.5f,63,19.5f,26.5f);
        Z(39,26,31,0,3); Z(63,15,31,0,4);
        X(15,43,63,0,3);
        foreach(int k in new[]{-1,1})
        {
            X(20+k*1.2f,46.6f,49.4f,0,.78f,Wall);
            Z(48+k*1.2f,18.8f,21.2f,0,.78f,Wall);
        }
        for(int i=-3;i<=3;i++) Block("Grille",48+i*.31f,.62f,20,.09f,.1f,2.4f,Dark);
        // 仅做井壁上段，避免挡住中庭下层。
        X(18.8f,46.8f,49.2f,-3,3); X(21.2f,46.8f,49.2f,-3,3);
        Z(46.8f,18.8f,21.2f,-3,3); Z(49.2f,18.8f,21.2f,-3,3);
        X(31,39,51,0,9); X(31,57,68,0,9);
        Arch(54,0,31,6,8);
        foreach(int x in new[]{49,59})
        {
            Block("Gatehouse",x,6,31,3.25f,12,4,Wall);
            Block("Crown",x,12,31,3.7f,.6f,4.5f,Dark);
            for(int j=-1;j<=1;j++) Block("Crenel",x+j*1.25f,12.8f,29.3f,.64f,1.16f,.75f,Pale);
            Block("Pennant",x,7.7f,28.9f,1.35f,5,.16f,Red,false);
        }
        m_gate=Group("Golden gate",54,0,31);
        keep=m_zone; m_zone=m_gate.transform;
        for(int k=-1;k<=1;k+=2)
        {
            Block("Door",54+k*1.5f,4,31,3,8,.56f,Dark);
            for(int j=0;j<3;j++)
                Block("Panel",54+k*1.5f,1.5f+2.4f*j,30.69f,2.1f,1.9f,.12f,Floor,false);
            Block("Gilt edge",54+k*.16f,4,30.68f,.1f,8,.08f,Gold,false);
        }
        m_zone=keep;
        Block("Lintel",54,9.5f,31,6.8f,3,1.5f,Dark);
        Branch(54,8.45f,30,.63f);

        for(int i=0;i<3;i++)
        {
            Block("Cornice",54,8.03f+i*.24f,30.2f,8+i*.3f,.22f,.58f,i==2?Gold:Pale,false);
            Block("Stair marker",58.8f,-.02f+i*.28f,26.5f,1.6f,.08f,.46f,Gold,false);
        }
        Zone("S3   内城前庭  /  C");
        Slab(42,68,31,51); Z(42,31,51,0,6); X(51,42,52,0,6); X(51,58,68,0,6);
        X(45,42,47,0,4); X(45,50,52,0,4); Z(52,45,47,0,4);
        X(47,52,59,0,3.6f); Z(68,31,33,0,5); Z(68,37,51,0,5);
        Arch(48.5f,0,45,3,3.4f); Hearth(2,45,0,48);
        Marker("Guard",49,0,39); Marker("Guard",58,0,36); Marker("Sentinel",56,0,41,2.15f);
        for(int j=0;j<3;j++) Column(43.3f,0,33+4*j,5);
        Zone("S2a   门内东翼  /  +5");
        Slab(68,78,33,37); X(33,68,78,0,5);
        Z(78,33,49,0,6); X(49,63,78,0,6);
        Stairs(76,37,76,46,0,5,4); Slab(63,78,46,49,5);
        X(46,67,74,0,6); Z(74,37,46,0,5.8f);
        Stairs(65,46,65,37,5,0,4); Z(63,37,46,0,4.8f);
        Z(67,37,46,0,5.8f); Z(63,46,49,5,1);
        Marker("Archer",71,5,47); Pickup(71,0,35);
    }

    private void Finale()
    {
        Zone("S4   金枝礼拜堂  /  26×26");
        Slab(52,58,51,52); Arch(55,0,51.5f,5,5,false,Gold);
        Block("Fog threshold",55,.02f,51.5f,5,.04f,1,Pale,false);
        Arena(55,65,0,26,5,15,false);
        foreach(int k in new[]{-1,1})
        {
            for(int j=0;j<3;j++)
            {
                float z=59+j*6;
                Column(55+k*11.6f,0,z,14);
                Block("Banner",55+k*12.7f,8,z+2, .12f,7,1.5f,Red,false);
                Beam("Vault",new Vector3(55+k*11.6f,14,z),new Vector3(55,20,z),.54f,.62f,Wall);
            }
            Column(55+k*6.7f,0,76,15);
        }
        Block("Apse",55,8,77.5f,12,16,.6f,Dark);
        Block("Dais",55,.35f,75.8f,8,.7f,3,Wall);
        Branch(55,3,76.9f,1.68f);
        Branch(55,15,77,2.9f);
        // 外檐将远景枝冠与室内圣徽分开。
        Block("Rear vault",55,15.4f,74,16,.7f,8,Wall);
        for(int k=-1;k<=1;k+=2)
        for(int j=0;j<2;j++)
        {
            Column(55+k*10.4f,0,57+j*16,13,.9f);
            Block("Side plinth",55+k*9, .65f,69-j*8,1.7f,1.3f,1.7f,Dark);
            Marker("Sculpture",55+k*9,1.3f,69-j*8,3,Pale);
        }
        Marker("Keeper",55,0,65,2.85f);
        LightAt(55,5,73,true,16);
    }

    // 在关卡边缘给出悬崖体量，遮盖上层以外的地下室外壳。
    private void Rim()
    {
        Zone("BG   岩壁与远景");
        for(int i=0;i<9;i++)
        {
            float x=3+i*4.35f;
            float h=3+(i*7%5);
            Block("West bluff",x,h*.5f-.1f,(i<4?51:46)+i%3,5.9f,h,16,Dark,false)
                .transform.rotation=Quaternion.Euler(0,i*17,0);
        }
        for(int k=0;k<7;k++)
        {
            float z=26+k*8;
            Block("Spur",-6,2,z,7,8+k%3*4,8,Floor)
                .transform.rotation=Quaternion.Euler(0,k*35,0);
            Block("East massif",87,1,z,11,11+k%4,10,Floor)
                .transform.rotation=Quaternion.Euler(0,k*65,0);
        }
        for(int k=-1;k<=1;k+=2)
        {
            Block("Buttress",11+k*6.4f,4.2f,12.8f,1.1f,8.4f,1.1f,Dark);
            Block("Drape",11+k*4.2f,4.4f,13.72f,1.36f,4.8f,.14f,Red,false);
            Block("Gold hem",11+k*4.2f,2.1f,13.6f,1.36f,.1f,.1f,Gold,false);
            Block("Aisle cap",11+k*4.55f,7.15f,14,5,.38f,1,Pale);
        }
        // 远端轮廓，无碰撞的体量代理。
        for(int i=0;i<7;i++)
        {
            float h=10+i*13%9;
            Block("Skyline",5+12*i,h/2-2,92,8,h,9,Floor,false);
        }
    }

    private void Player()
    {
        Zone("Preview   跑图与相机");
        var cam = Group("Main Camera",11,3,0).AddComponent<Camera>();
        cam.tag="MainCamera";
        cam.fieldOfView=70;
        cam.nearClipPlane=.12f;
        cam.farClipPlane=240;
        cam.transform.rotation=Quaternion.Euler(12,0,0);
        cam.gameObject.AddComponent<AudioListener>();

        // 只保留预制体副本的外形、Animator、玩家胶囊。隔离 GF 和正式存档逻辑。
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GameMain/Entities/Player/Male.prefab");
        var player=Object.Instantiate(source,m_zone);
        player.name="Walker  /  Male 1:1";
        player.transform.SetPositionAndRotation(new Vector3(11,.06f,4),Quaternion.identity);
        foreach(var component in player.GetComponentsInChildren<MonoBehaviour>(true))
            if(component) Object.DestroyImmediate(component);
        var body=player.GetComponent<CharacterController>();
        foreach(var c in player.GetComponentsInChildren<Collider>(true))
            if(c!=body) c.enabled=false;
        foreach(var rigid in player.GetComponentsInChildren<Rigidbody>(true)) rigid.isKinematic=true;
        var animator=player.GetComponent<Animator>();
        animator.applyRootMotion=false;
        animator.fireEvents=false;
        var script=player.AddComponent<V8Walkthrough>();
        var so=new SerializedObject(script);
        void Bind(string field,Object item) => so.FindProperty("m_"+field).objectReferenceValue=item;
        Bind("camera",cam); Bind("seal",m_seal); Bind("north",m_north); Bind("gate",m_gate);
        Bind("side",m_side); Bind("grate",m_grate); Bind("ladder",m_ladder);
        var fires=so.FindProperty("m_fires");
        fires.arraySize=3;
        for(int i=0;i<3;i++) fires.GetArrayElementAtIndex(i).objectReferenceValue=m_fires[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        Debug.Log($"V8 player capsule {body.height}, radius {body.radius}, scale {body.transform.lossyScale}");
    }
}
