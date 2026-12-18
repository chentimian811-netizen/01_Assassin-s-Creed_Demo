using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public sealed partial class V9WhiteboxBuilder
{
    private const string CheckKey = "V9Preview.InProgress";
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
        EditorSceneManager.OpenScene(ScenePath);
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
        Debug.Log("V9 checks "+n+" / issues "+errors);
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
        for(int i=0;i<2400;i++)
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
        // 胶囊静止时根节点有皮肤宽度的偏移。
        var delta=body.transform.position-end;
        float foot=delta.y+body.center.y-body.height/2-body.skinWidth;
        delta.y=0;
        if(delta.magnitude>.10f || Mathf.Abs(foot)>.17f)
        {
            errors++;
            Debug.LogWarning("V9 FAIL "+n+" expected "+end+" got "+body.transform.position);
            Set(x,z,h);
        }
    }

    static void Shot(string name,Vector3 p,Vector3 aim,float fov=65)
    {
        if(!graphics) return;
        walker.SendMessage("LateUpdate");
        cam.transform.SetPositionAndRotation(p,Quaternion.LookRotation(aim-p));
        cam.fieldOfView=fov;
        var rt=RenderTexture.GetTemporary(1440,864,24);
        var old=RenderTexture.active;
        cam.targetTexture=rt;
        cam.Render();
        RenderTexture.active=rt;
        var t=new Texture2D(1440,864,TextureFormat.RGB24,false);
        t.ReadPixels(new Rect(0,0,1440,864),0,0);
        t.Apply();
        File.WriteAllBytes("Logs/V9-"+name+".png",t.EncodeToPNG());
        RenderTexture.active=old;
        cam.targetTexture=null;
        RenderTexture.ReleaseTemporary(rt);
        Object.Destroy(t);
    }

    static void Require(bool ok,string message)
    {
        if(ok)return;
        Debug.LogError("V9 FAIL "+message);
        errors++;
    }

    static void Test()
    {
        walker=Object.FindObjectOfType<V8Walkthrough>();
        body=walker.GetComponent<CharacterController>();
        cam=Camera.main;
        graphics=SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null;
        Debug.Log("V9 play "+Time.frameCount+" start "+body.transform.position+" graphics "+graphics);
        foreach(var tr in body.GetComponentsInChildren<Transform>(true))
            Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject)==0,"missing player script");
        var pieces=Object.FindObjectsOfType<UnityEngine.ProBuilder.ProBuilderMesh>();
        Require(pieces.Length>900,"ProBuilder meshes are present");
        foreach(var pb in pieces)
        {
            var mf=pb.GetComponent<MeshFilter>();
            Require(mf.sharedMesh && mf.sharedMesh.vertexCount>0,"missing mesh "+pb.name);
            if(pb.TryGetComponent<MeshCollider>(out var mc)) Require(mc.sharedMesh,"missing collider "+pb.name);
        }
        Shot("start",cam.transform.position,cam.transform.position+cam.transform.forward,62);
        Set(0,139,0); Use();
        Set(-20.5f,104,0); Use();
        Set(-10.6f,30,0); Use();
        Require(GameObject.Find("Golden gate") && GameObject.Find("Shortcut B") && GameObject.Find("West door"),"backwards locks");
        Set(-9.3f,8.85f,4.5f);
        var sign=new Vector3(0,12.5f,139.5f);
        bool Hidden(float x,float z,float h=0)=>Physics.Linecast(new Vector3(x,h+2.06f,z),sign,1);
        Require(Hidden(-9.3f,8.85f,4.5f) && Hidden(0,8) && Hidden(0,35) && Hidden(0,44),"initial sightline to golden gate");
        Walk(-9.3f,10,4.5f); Walk(-9.3f,23.7f);
        Shot("nave",new Vector3(-10.9f,2.5f,22.5f),new Vector3(0,3,27),70);
        Walk(0,23.7f); Walk(0,34); Walk(0,44);
        Shot("fork",new Vector3(0,2.5f,36.8f),new Vector3(0,5.8f,51),69);
        // 先验证东扉不能反开。沿西墓道横穿桥底，从东崖脚接回旧大道。
        Walk(12,44); Walk(12,60); Use();
        Require(GameObject.Find("Cemetery gate"),"cemetery gate opens from wrong side");
        Walk(12,44); Walk(-11,44); Walk(-11,59); Walk(-11,68);
        Shot("underpass",new Vector3(-13,2.35f,68.3f),new Vector3(6,3,68),64);
        Walk(-3,68); Walk(12,68); Walk(12,78);
        Require(Hidden(12,78),"aqueduct reveals gate before turn");
        Walk(12,80); Walk(13.95f,84); Walk(13.95f,90); Walk(12,94.65f); Walk(0,94.65f);
        Walk(0,100);
        Shot("breach",new Vector3(0,2.35f,100),new Vector3(0,14,142),60);
        Require(!Hidden(0,100),"gold sign occluded");
        for(int i=0;i<130;i++) body.Move(new Vector3(0,-.049f,.07f));
        Require(body.transform.position.z<105,"breach passable");

        // 从汇合处反向走上屋脊，经过刚才的桥下水庭上方，再从钟楼回到分岔口。
        Walk(0,94.65f); Walk(-12.25f,94.65f); Walk(-12.25f,77,6); Walk(-3,77,6);
        Walk(-3,68,9); Walk(-3,60,12);
        Require(!Hidden(-3,60,12),"rooftop preview hidden");
        Shot("ridge",new Vector3(-3,14.6f,56.6f),new Vector3(-2,11,89),64);
        Walk(-3,54.5f,12); Walk(12,54.5f,12);
        Shot("bridge",new Vector3(15,14.3f,54),new Vector3(0,13,47),70);
        Walk(21,54.5f,12); Walk(21,57,12);
        Shot("belfry",new Vector3(20,14.5f,58),new Vector3(-3,7,67),65);
        Walk(21,51.65f,12); Walk(27,51.65f,12); Walk(27,67,6); Walk(23,67,6); Walk(23,51); Walk(19,51);
        Walk(19,56); Walk(12,56); Walk(12,44);
        Shot("church",new Vector3(11,2.7f,46),new Vector3(-1,5,37),65);
        // 再正向上钟楼并下到断墙，沿另一侧回到东扉，开门后从墓园回教堂。
        Walk(12,56); Walk(19,56); Walk(19,51); Walk(23,51); Walk(23,67,6); Walk(27,67,6);
        Walk(27,51.65f,12); Walk(21,51.65f,12); Walk(21,54.5f,12); Walk(-3,54.5f,12);
        Walk(-3,77,6); Walk(-12.25f,77,6); Walk(-12.25f,94.65f);
        Shot("reveal",new Vector3(-10.4f,2.45f,94.85f),new Vector3(0,7,105),65);
        Walk(0,94.65f); Walk(12,94.65f); Walk(13.95f,90); Walk(13.95f,84); Walk(12,80);
        Walk(12,64); Use();
        Require(!GameObject.Find("Cemetery gate"),"cemetery shortcut still closed");
        Walk(12,44); Walk(0,44); Walk(0,35);
        Shot("return",new Vector3(0,2.4f,35),new Vector3(11,2,29),64);
        Require(!Physics.Linecast(new Vector3(0,2,35),new Vector3(14.5f,1.35f,28),1),"mortuary occluded");
        Require(Physics.Linecast(new Vector3(-9.3f,6.56f,8.85f),new Vector3(14.5f,1.35f,28),1),"stair visible from spawn");
        Walk(0,31); Walk(15,31);
        Shot("stair",new Vector3(15,2.6f,32.8f),new Vector3(15,-1,26),65);
        Walk(15,22,-2.5f);
        Shot("crypt",new Vector3(15,2.2f,27.32f),new Vector3(15,-3.3f,17.5f),63);
        Walk(15,15,-5); Walk(19.5f,15,-5); Walk(19.5f,28.5f,-10);
        Walk(15,28.5f,-10); Walk(15,15,-15); Walk(19.5f,15,-15); Walk(19.5f,30,-20);
        CheckUnderground();
        Shot("plaza",new Vector3(8,3,131),new Vector3(0,14,142),65);
        Walk(6,133); Walk(6,109);
        Shot("reverse",new Vector3(0,2.4f,111),new Vector3(0,7,45),62);
        Walk(0,109); Walk(-6,109); Walk(-6,119); Walk(-18.5f,119); Walk(-18.5f,108);
        Walk(-20.5f,108); Use();
        Require(!GameObject.Find("Shortcut B") && !GameObject.Find("West door"),"plaza unlocks both ends");
        Walk(-20.5f,30); Walk(0,30); Walk(-20.5f,30); Walk(-20.5f,108);
        Walk(-18.5f,108); Walk(-18.5f,133); Walk(0,133); Walk(0,139);
        CheckCitadel();
        RenderSettings.fog=false;
        Shot("opening",new Vector3(24,78,30),new Vector3(0,0,63),55);
        Shot("aerial",new Vector3(70,169,62),new Vector3(0,0,105),48);
    }
}
