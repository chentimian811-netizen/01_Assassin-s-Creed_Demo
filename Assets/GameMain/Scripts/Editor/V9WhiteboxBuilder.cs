using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.ProBuilder;
using Object = UnityEngine.Object;

/// <summary>V9.1 独立跑图场景。以米为单位，北为 +Z，所有建筑使用可直接编辑的 ProBuilder 网格。</summary>
public sealed partial class V9WhiteboxBuilder
{
    private const string ScenePath = "Assets/GameMain/Scenes/Level01_V9_1.unity";
    private const int Floor=0, Wall=1, Pale=2, Dark=3, Gold=4, Red=5, Water=6, Fire=7, Trim=8, Shadow=9;
    private readonly Material[] m_mat = new Material[10];
    private Transform m_zone;
    private GameObject m_seal, m_north, m_gate, m_side, m_grate, m_ladder;
    private readonly Transform[] m_fires = new Transform[3];

    [MenuItem("ACDemo/Level/V9/Create 9.1 ProBuilder copy")]
    public static void Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var kit = new V9WhiteboxBuilder();
        kit.Setup();
        kit.Nave();
        kit.Choir();
        kit.Mortuary();
        kit.PilgrimRoad();
        kit.Underground();
        kit.Plaza();
        kit.Citadel();
        kit.Horizon();
        kit.Player();
        var path = AssetDatabase.GenerateUniqueAssetPath(ScenePath);
        if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException(path);
        Debug.Log("V9.1 saved " + path + " / ProBuilder meshes " + Object.FindObjectsOfType<ProBuilderMesh>().Length);
        if (SceneView.lastActiveSceneView != null)
            SceneView.lastActiveSceneView.LookAt(new Vector3(0,0,75), Quaternion.Euler(49,-20,0), 96);
    }

    private void Setup()
    {
        string[] colors = { "898784","B6B2A7","E6DAC0","505360","FFBB42","862F32","6DABBA","FF913F","B18A53","302E35" };
        string[] names = { "Flagstone","Limestone","Alabaster","Slate","Sun","Wine","Glacier","Candle","Brass","Pitch" };
        const string folder = "Assets/GameMain/Art/Blockout/V9";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/GameMain/Art/Blockout", "V9");
        for (int i = 0; i < names.Length; i++)
        {
            string path = folder + "/" + names[i] + ".mat";
            m_mat[i] = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m_mat[i]) continue;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            ColorUtility.TryParseHtmlString("#" + colors[i], out Color c);
            mat.SetColor("_BaseColor", c);
            mat.SetFloat("_Smoothness", i == Water ? .72f : .12f);
            if (i == Gold || i == Fire || i == Water)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", c.linear * (i == Fire ? 3 : i==Gold ? 1.1f : .42f));
            }
            AssetDatabase.CreateAsset(mat, path);
            m_mat[i] = mat;
        }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.59f,.66f,.79f);
        RenderSettings.ambientEquatorColor = new Color(.43f,.48f,.58f);
        RenderSettings.ambientGroundColor = new Color(.27f,.24f,.25f);
        // 降低蓝天与地平线的反差，不影响工程全局的天空材质。
        const string skyPath=folder+"/Overcast.mat";
        var sky=AssetDatabase.LoadAssetAtPath<Material>(skyPath);
        if(!sky)
        {
            sky=new Material(Shader.Find("Skybox/Procedural"));
            sky.SetColor("_SkyTint",new Color(.55f,.52f,.46f));
            sky.SetColor("_GroundColor",new Color(.46f,.49f,.54f));
            sky.SetFloat("_AtmosphereThickness",1.23f);
            sky.SetFloat("_Exposure",.8f);
            AssetDatabase.CreateAsset(sky,skyPath);
        }
        RenderSettings.skybox=sky;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = .0058f;
        RenderSettings.fogColor = new Color(.52f,.59f,.66f);
        var sun = new GameObject("暮日  /  西窗").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(41,52,0);
        sun.color = new Color(1,.86f,.69f);
        sun.shadows = LightShadows.Soft;
        sun.intensity = 1.48f;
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


    // 每面独立索引，重合顶点由 ProBuilder 建立共享关系，修改单个面时相邻面会跟随。
    private class Stone
    {
        public readonly List<Vector3> vertices = new List<Vector3>();
        public readonly List<Face> faces = new List<Face>();

        public void Panel(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int n=vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            faces.Add(new Face(new[] {n,n+1,n+2,n,n+2,n+3}));
        }

        private void Cap(Vector3[] ring, bool reverse)
        {
            int start=vertices.Count;
            vertices.AddRange(ring);
            var indices=new int[3*(ring.Length-2)];
            for(int i=0;i<ring.Length-2;i++)
            {
                indices[i*3]=start;
                indices[i*3+1]=start+i+(reverse?2:1);
                indices[i*3+2]=start+i+(reverse?1:2);
            }
            faces.Add(new Face(indices));
        }

        // 由下往上放样。底环沿 X 到 Z 绕行，允许不同高度、切角和偏心顶面。
        public void Loft(Vector3[] low, Vector3[] top)
        {
            Cap(low,false);
            Cap(top,true);
            for(int i=0;i<low.Length;i++)
            {
                int j=(i+1)%low.Length;
                Panel(low[i],top[i],top[j],low[j]);
            }
        }

        public void Prism(float w,float h,float d,int sides=4,float taper=1,float skew=0)
        {
            var low=new Vector3[sides];
            var top=new Vector3[sides];
            for(int i=0;i<sides;i++)
            {
                float a=(i+.5f)*Mathf.PI*2/sides;
                float r=.5f/Mathf.Cos(Mathf.PI/sides);
                var p=new Vector3(w*r*Mathf.Cos(a),0,d*r*Mathf.Sin(a));
                low[i]=p-Vector3.up*h*.5f;
                top[i]=p*taper+new Vector3(skew,h*.5f,0);
            }
            Loft(low,top);
        }
    }

    private GameObject Build(Stone stone,string name,Vector3 position,int mat,bool solid)
    {
        var pb=ProBuilderMesh.Create(stone.vertices,stone.faces);
        pb.name=name;
        pb.transform.SetParent(m_zone,false);
        pb.transform.position=position;
        pb.GetComponent<MeshRenderer>().sharedMaterial=m_mat[mat];
        if(solid) pb.gameObject.AddComponent<MeshCollider>().sharedMesh=pb.GetComponent<MeshFilter>().sharedMesh;
        return pb.gameObject;
    }

    private GameObject Block(string name,float x,float y,float z,float w,float h,float d,
        int mat=Wall,bool solid=true,PrimitiveType shape=PrimitiveType.Cube)
    {
        var mesh=new Stone();
        mesh.Prism(w,h,d,shape==PrimitiveType.Cube ? 4 : 12);
        return Build(mesh,name,new Vector3(x,y,z),mat,solid);
    }

    private void Spire(float x,float y,float z,float width,float height,int mat=Dark)
    {
        var roof=new Stone();
        roof.Prism(width,height,width,8,.025f);
        Build(roof,"尖顶",new Vector3(x,y+height/2,z),mat,false);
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

        }
        Rib(new Vector3(x,y+clear,z),a,.54f,.82f,mat);
        if(east) m_zone.rotation = Quaternion.Euler(0,90,0);
        m_zone = saved;
    }

    // 两段弧形石肋合在一个物件内，保留拱顶和每段拱券的可编辑边。
    private GameObject Rib(Vector3 p,float radius,float width,float depth,int mat)
    {
        var s=new Stone();
        for(int k=-1;k<=1;k+=2)
        {
            Vector3 Point(float t,float edge,float z)
            {
                float a=t*1.15f;
                float r=radius/(1-Mathf.Cos(1.15f));
                return new Vector3(k*(radius-r*(1-Mathf.Cos(a))+edge*Mathf.Cos(a)),(r+edge)*Mathf.Sin(a),z);
            }
            float h=width/2,d=depth/2*k;
            for(int i=0;i<7;i++)
            {
                float a=i/7f,b=(i+1)/7f;
                var u=Point(a,h,-d); var v=Point(a,h,d); var w=Point(a,-h,d); var q=Point(a,-h,-d);
                var U=Point(b,h,-d); var V=Point(b,h,d); var W=Point(b,-h,d); var Q=Point(b,-h,-d);
                s.Panel(u,U,V,v); s.Panel(v,V,W,w); s.Panel(w,W,Q,q); s.Panel(q,Q,U,u);
                if(i==0) s.Panel(u,v,w,q);
                if(i==6) s.Panel(U,Q,W,V);
            }
        }
        return Build(s,"尖拱肋",p,mat,false);
    }

    // 踏面只负责外观。连续斜坡的上表面严格连接两端平台，避免相机逐级抖动。
    private void Stairs(float x,float z,float endX,float endZ,float y,float top,float width)
    {
        var saved = m_zone;
        m_zone = Group("Stair " + y + " to " + top,x,y,z).transform;
        Vector3 run = new Vector3(endX-x,0,endZ-z);
        float length = run.magnitude, rise = top-y;
        int count = Mathf.CeilToInt(Mathf.Abs(rise)/.2f);
        // 每一跑共用一个连续的台阶网格，平台和两侧留给设计师独立编辑。
        var steps=new Stone();
        float w=width/2, dz=length/count, dy=rise/count;
        for(int i=0;i<count;i++)
        {
            float a=i*dz,b=(i+1)*dz,h=i*dy;
            Vector3 L(float z,float level)=>new Vector3(-w,level,z);
            Vector3 R(float z,float level)=>new Vector3(w,level,z);
            float topY=h+Mathf.Max(dy,0), front=h-.44f, back=h+dy-.44f;
            steps.Panel(L(a,topY),L(b,topY),R(b,topY),R(a,topY));
            steps.Panel(L(a,front),R(a,front),R(b,back),L(b,back));
            steps.Panel(L(a,front),L(b,back),L(b,topY),L(a,topY));
            steps.Panel(R(a,front),R(a,topY),R(b,topY),R(b,back));
            if(dy>0) steps.Panel(L(a,h),L(a,topY),R(a,topY),R(a,h));
            else steps.Panel(L(b,h+dy),R(b,h+dy),R(b,h),L(b,h));
        }
        steps.Panel(new Vector3(-w,-.44f,0),new Vector3(-w,0,0),new Vector3(w,0,0),new Vector3(w,-.44f,0));
        steps.Panel(new Vector3(-w,rise,length),new Vector3(-w,rise-.44f,length),
                    new Vector3(w,rise-.44f,length),new Vector3(w,rise,length));
        Build(steps,"踏步",m_zone.position,Floor,false).transform.rotation=Quaternion.LookRotation(run);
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
        b.intensity = warm ? 8 : 6;
        b.range = range;
    }

    private void Hearth(int i,float x,float y,float z)
    {
        var parent = m_zone;
        m_zone = m_fires[i] = Group("Fire " + "ABC"[i],x,y,z).transform;
        Block("Ash",x,y+.13f,z,1.35f,.26f,1.35f,Dark,false,PrimitiveType.Cylinder);
        for(int s=-1;s<=1;s++)
            Block("Fire",x+s*.23f,y+.61f,z,.25f,s==0?1.24f:.7f,.25f,Fire,false,PrimitiveType.Cylinder)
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
        Block(name+" head",x,y+.91f*h,z,.21f*h,.21f*h,.21f*h,mat,false,PrimitiveType.Cylinder);
    }

    private void Pickup(float x,float y,float z) =>
        Block("Pickup",x,y+.75f,z,.44f,.44f,.44f,Gold,false).transform.rotation=Quaternion.Euler(45,0,45);

    private void Player()
    {
        Zone("Preview   跑图与相机");
        var cam = Group("Main Camera",-9.3f,7.32f,5.45f).AddComponent<Camera>();
        cam.tag="MainCamera";
        cam.fieldOfView=62;
        cam.nearClipPlane=.12f;
        cam.farClipPlane=410;
        cam.transform.rotation=Quaternion.Euler(12,0,0);
        cam.gameObject.AddComponent<AudioListener>();

        // 只保留预制体副本的外形、Animator、玩家胶囊。隔离 GF 和正式存档逻辑。
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GameMain/Entities/Player/Male.prefab");
        var player=Object.Instantiate(source,m_zone);
        player.name="Walker  /  Male 1:1";
        player.transform.SetPositionAndRotation(new Vector3(-9.3f,4.56f,8.85f),Quaternion.identity);
        foreach(var component in player.GetComponentsInChildren<MonoBehaviour>(true))
            if(component) Object.DestroyImmediate(component);
        foreach(var child in player.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(child.gameObject);
        var body=player.GetComponent<CharacterController>();
        foreach(var c in player.GetComponentsInChildren<Collider>(true))
            if(c!=body) c.enabled=false;
        foreach(var rigid in player.GetComponentsInChildren<Rigidbody>(true)) rigid.isKinematic=true;
        var animator=player.GetComponent<Animator>();
        animator.applyRootMotion=false;
        animator.fireEvents=false;
        // 在批处理首次导入后也要绑定磁盘上的脚本资源，避免保存临时的 MonoScript 实例。
        var sourceScript=AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/GameMain/Scripts/Level/V8Walkthrough.cs");
        var script=player.AddComponent<V8Walkthrough>();
        var so=new SerializedObject(script);
        so.FindProperty("m_Script").objectReferenceValue=sourceScript;
        void Bind(string field,Object item) => so.FindProperty("m_"+field).objectReferenceValue=item;
        Bind("cloisterGate",m_cloisterGate); Bind("churchDoor",m_churchDoor); Bind("camera",cam); Bind("seal",m_seal); Bind("north",m_north); Bind("gate",m_gate);
        Bind("side",m_side); Bind("grate",m_grate); Bind("ladder",m_ladder);
        var fires=so.FindProperty("m_fires");
        fires.arraySize=3;
        for(int i=0;i<3;i++) fires.GetArrayElementAtIndex(i).objectReferenceValue=m_fires[i];
        so.FindProperty("m_v9").boolValue=true;
        so.ApplyModifiedPropertiesWithoutUndo();
        Debug.Log($"V9 player capsule {body.height}, radius {body.radius}, scale {body.transform.lossyScale}");
    }
}
