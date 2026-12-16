using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public static class V8RouteCheck
{
    private const string Scene = "Assets/GameMain/Scenes/Level01_V8.unity";
    private const string CheckKey = "V8Preview.InProgress";
    static CharacterController body;
    static V8Walkthrough walker;
    static int errors, n;
    static Camera cam;
    static bool graphics;
    static float y => body.transform.position.y;

    // 仅供后台 Unity 验证。不会切换正在交互使用的编辑器，也不保存运行期修改。
    public static void Run()
    {
        if(!Application.isBatchMode) throw new System.InvalidOperationException("Use Unity -batchmode");
        EditorSceneManager.OpenScene(Scene);
        SessionState.SetBool(CheckKey, true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void OnLoad()
    {
        if (Application.isBatchMode && SessionState.GetBool(CheckKey,false))
            EditorApplication.update+=Watch;
    }

    static void Watch()
    {
        if(!EditorApplication.isPlaying || Time.frameCount<6) return;
        EditorApplication.update-=Watch;
        SessionState.SetBool(CheckKey,false);
        try { Test(); }
        catch(System.Exception ex){ Debug.LogException(ex); errors++; }
        Debug.Log("V8 checks "+n+" / issues "+errors);
        EditorApplication.Exit(errors==0?0:1);
    }

    static void Set(float x,float z,float h)
    {
        body.enabled=false;
        body.transform.position=new Vector3(x,h+.05f,z);
        body.enabled=true;
        Physics.SyncTransforms();
    }
    static void Use()
    {
        walker.SendMessage("Interact",true);
        Physics.SyncTransforms();
    }
    // 按实际角色的胶囊移动，每步约为 60 帧下的跑步距离。失败时记录并从目标点继续排查。
    static void Walk(float x,float z,float h=0)
    {
        var end=new Vector3(x,h,z);
        for(int i=0;i<900;i++)
        {
            Vector3 v=end-body.transform.position;
            v.y=0;
            if(v.magnitude<.045f) break;
            var old=body.transform.position;
            body.Move(Vector3.ClampMagnitude(v,.057f)+Vector3.down*.067f);
            if(Vector3.Distance(old,body.transform.position)<.00005f) break;
        }
        for(int i=0;i<7;i++) body.Move(Vector3.down*.065f);
        n++;
        // 胶囊静止时根节点有皮肤宽度的偏移。螺旋梯内圈会先接触前一阶的棱边。
        var delta=body.transform.position-end;
        float foot=delta.y+body.center.y-body.height/2-body.skinWidth;
        delta.y=0;
        bool spiral=x>=55.5f && x<=62.5f && z>=19.5f && z<=26.5f && h>=-4;
        if(delta.magnitude>.10f || Mathf.Abs(foot)>(spiral ? .205f : .14f))
        {
            errors++;
            Debug.LogWarning("V8 FAIL "+n+" expected "+end+" got "+body.transform.position);
            Set(x,z,h);
        }
    }

    static void Shot(string name,Vector3 p,Vector3 aim,float fov=65)
    {
        if(!graphics) return;
        cam.transform.SetPositionAndRotation(p,Quaternion.LookRotation(aim-p));
        cam.fieldOfView=fov;
        var rt=RenderTexture.GetTemporary(1000,600,24);
        var old=RenderTexture.active;
        cam.targetTexture=rt;
        cam.Render();
        RenderTexture.active=rt;
        var t=new Texture2D(1000,600,TextureFormat.RGB24,false);
        t.ReadPixels(new Rect(0,0,1000,600),0,0);
        t.Apply();
        File.WriteAllBytes("Logs/V8-"+name+".png",t.EncodeToPNG());
        RenderTexture.active=old;
        cam.targetTexture=null;
        RenderTexture.ReleaseTemporary(rt);
        Object.Destroy(t);
    }

    static void Require(bool ok,string message)
    {
        if(ok)return;
        Debug.LogError("V8 FAIL "+message);
        errors++;
    }

    static void Test()
    {
        walker=Object.FindObjectOfType<V8Walkthrough>();
        body=walker.GetComponent<CharacterController>();
        cam=Camera.main;
        graphics=SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null;
        Debug.Log("V8 play "+Time.frameCount+" start "+body.transform.position+" graphics "+graphics);
        var bounds=new Bounds();
        bool first=true;
        foreach(var r in body.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if(!r.enabled)continue;
            var mesh=new Mesh();r.BakeMesh(mesh);
            foreach(var pt in mesh.vertices)
            {
                var world=r.transform.TransformPoint(pt);
                if(first){bounds=new Bounds(world,Vector3.zero);first=false;}
                bounds.Encapsulate(world);
            }
            Object.Destroy(mesh);
        }
        Debug.Log("V8 Standing size "+bounds.size);
        Shot("start",cam.transform.position,cam.transform.position+cam.transform.forward,70);
        // 独立检查各处反向门禁和螺旋梯的内外侧，再回起点连续跑全程。
        Set(54,29,0); Use();
        Set(41,13.4f,0); Use();
        Set(34,39.5f,-12); Use();
        Require(GameObject.Find("Golden gate") && GameObject.Find("Shortcut B") &&
                GameObject.Find("Release from gallery") && GameObject.Find("North lock"),"closed locks");
        foreach(float radius in new[]{1.6f,2.75f})
        {
            Set(59,28,-4);
            for(int i=0;i<20;i++)
            {
                float a=(90-(i+.5f)*13.5f)*Mathf.Deg2Rad;
                Walk(59+radius*Mathf.Cos(a),23+radius*Mathf.Sin(a),-4+(i+1)*.2f);
            }
            Walk(54,23);
        }
        Set(11,4,0);
        Walk(11,12);Walk(11,16.7f);Walk(8.2f,16.85f);Walk(8.2f,19);Walk(8.2f,24);
        Walk(8,29);Walk(8,38.5f,4);Walk(4.7f,38.5f,4);Walk(4.7f,29,8);Walk(7,28,8);
        Walk(4.7f,29,8);Walk(4.7f,38.5f,4);Walk(8,38.5f,4);
        Walk(8,29);Walk(8.2f,23);Walk(14,23);Walk(23,23);Walk(37,23);
        Shot("gate",new Vector3(35,2.3f,23),new Vector3(54,5,31),64);
        Walk(37,19);Walk(17,19);Walk(7.6f,19,-4);Walk(7.6f,16,-4);
        Walk(17.5f,16,-8);Walk(17.5f,19,-8);Walk(7.5f,19,-12);Walk(7.5f,23,-12);
        Walk(21,22,-12);Walk(28,22,-12);Walk(36,22,-12);Walk(36,15,-12);Walk(36,22,-12);
        Walk(45,22,-12);Walk(57,23,-12);Walk(57,35,-12);Walk(45,35,-8);
        Shot("court",new Vector3(46.85f,-5.8f,34.4f),new Vector3(54,-10,28));
        Walk(44,27,-8);Walk(28,27,-12);Walk(28,22,-12);Walk(28,27,-12);Walk(44,27,-8);Walk(44,35,-8);
        Walk(33,35,-12);Walk(28,36,-12);Walk(14,36,-12);Walk(15.5f,39,-12);Use();
        Require(!GameObject.Find("North lock"),"seal releases north stairs");
        Walk(13,42,-12);Walk(13,55.6f,-8);Walk(21,55.6f,-8);Walk(21,43,-4);Walk(34,43,-4);
        Shot("bridge",new Vector3(29,-1.35f,41.33f),new Vector3(29,-10.5f,36.7f));
        Shot("hall",new Vector3(33,-9.6f,31),new Vector3(31,-7,42));
        Use();Use();
        Require(y < -11,"descend C3");
        Use();
        Require(y > -5,"climb C3");
        if(y< -5 || GameObject.Find("Ladder")==null) errors++;
        Walk(56,43,-4);Walk(56,28,-4);Walk(59,28,-4);
        for(int i=0;i<20;i++)
        {
            float a=(90-(i+.5f)*13.5f)*Mathf.Deg2Rad;
            Walk(59+2.05f*Mathf.Cos(a),23+2.05f*Mathf.Sin(a),-4+(i+1)*.2f);
        }
        Walk(54,23);Debug.Log("V8 spiral exit "+body.transform.position);Walk(52,26);Walk(44,26);Walk(44,17);Walk(41,16.5f);Use();
        Walk(41,12);Walk(15,12);
        Walk(41,12);Walk(41,17);Walk(44,17);Walk(44,26);Walk(54,27);Walk(54,29);Use();
        Require(!GameObject.Find("Golden gate") && !GameObject.Find("Shortcut B"),"opened gates");
        Walk(54,35);Walk(70,35);Walk(76,35);Walk(76,47.4f,5);
        Walk(65,47.4f,5);Walk(65,35);Walk(54,35);Walk(48.5f,43);Walk(48.5f,49);Walk(55,49);Walk(55,56);
        Shot("final",new Vector3(55,3,52.6f),new Vector3(55,4,73));
        Walk(55,65);
        // 观察窗要能看到实际篝火，而非只看到梯口。
        if(Physics.Linecast(new Vector3(29,-1.8f,41.45f),new Vector3(29,-11,36.7f),out var hit,1))
        {Debug.LogWarning("V8 fire blocked "+hit.collider.name+" "+hit.point);errors++;}
        if(Physics.Linecast(new Vector3(37,1.65f,23.5f),new Vector3(54,9.5f,30),out var gateHit,1))
        {Debug.LogWarning("V8 sign blocked "+gateHit.collider.name+" "+gateHit.point);errors++;}
        Shot("aerial",new Vector3(44,93,-22),new Vector3(40,0,38),52);
    }
}
