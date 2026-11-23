using System;
using System.IO;
using System.Linq;
using System.Text;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class DungeonChecks
{
    [MenuItem("Tools/Underdog/Dungeon/4 - Check Planned Dungeon (Edit Mode)")]
    public static void Run()
    {
        if(Application.isPlaying)throw new InvalidOperationException("Execute fora do Play Mode.");
        var scene=EditorSceneManager.GetActiveScene();
        bool opened=scene.path!=DungeonGenerator.Destination;
        if(opened&&scene.isDirty)throw new InvalidOperationException("Salve a cena aberta antes de verificar outra.");
        string previous=scene.path;
        if(opened)scene=EditorSceneManager.OpenScene(DungeonGenerator.Destination);
        var plan=DungeonLayout.Read();
        DungeonGenerator.ValidateInterface(scene);
        var dungeon=scene.GetRootGameObjects().Single(g=>g.name=="Dungeon");
        var navigation=dungeon.GetComponent<ArenaNavigation>();
        var waves=UnityEngine.Object.FindFirstObjectByType<WaveManager>();
        var director=dungeon.GetComponent<DungeonSpawnDirector>();
        var cc=waves.jogador.GetComponent<CharacterController>();
        bool controller=cc.enabled;var original=waves.jogador.transform.position;
        var savedPoints=waves.spawnPoints;
        var data=NavMesh.AddNavMeshData(navigation.dados);
        var report=new StringBuilder("# Validação automatizada da masmorra\n\n");
        try
        {
            Assert(plan.rooms.Length==7,"Sete salas reais.");
            Assert(DungeonLayout.Cells(plan).Count==666,"Planta não deve mudar silenciosamente.");
            var invalid=JsonUtility.FromJson<DungeonLayout.Plan>(JsonUtility.ToJson(plan));invalid.rooms[6].x+=100;
            bool rejected=false;try{DungeonLayout.Validate(invalid);}catch(InvalidOperationException){rejected=true;}
            Assert(rejected,"Flood fill deve rejeitar sala desconectada.");
            Assert(waves.ondas.Length==5,"Cinco ondas preservadas.");
            Assert(director.pontos.Length>=100,"Spawns da masmorra preparados.");
            Physics.SyncTransforms();cc.enabled=false;
            int checkedCells=0;var path=new NavMeshPath();
            foreach(var cell in DungeonLayout.Cells(plan).Keys)
            {
                var position=new Vector3(cell.x+1,.06f,cell.y+1);
                if(!NavMesh.SamplePosition(position,out var hit,.3f,NavMesh.AllAreas))continue;
                if(Physics.CheckCapsule(hit.position+Vector3.up*.5f,hit.position+Vector3.up*1.5f,.45f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                waves.jogador.transform.position=hit.position;director.Atualizar();
                Assert(waves.spawnPoints.Length>0,"Sem spawn seguro local em "+position);
                foreach(var point in waves.spawnPoints)
                {
                    Assert(Vector3.Distance(hit.position,point.position)<=director.distanciaMaxima+0.1f,"Spawn remoto.");
                    Assert(NavMesh.CalculatePath(hit.position,point.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,"Spawn desconectado.");
                }
                checkedCells++;
            }
            Assert(checkedCells>400,"Cobertura insuficiente.");
            DungeonGenerator.ValidatePassages(plan,dungeon.transform);
            report.AppendLine($"PASS: planta/flood fill/negativo; {checkedCells} posições caminháveis com spawns locais seguros e conectados; cinco ondas; {director.pontos.Length} spawns totais.");
            foreach(var gate in plan.gates.Where(g=>!g.terminal))
            {
                var tangent=Quaternion.Euler(0,gate.yaw,0)*Vector3.forward;
                var a=new Vector3(gate.x,0,gate.z)-tangent*1.5f;
                var b=new Vector3(gate.x,0,gate.z)+tangent*1.5f;
                Assert(NavMesh.SamplePosition(a,out var from,1,NavMesh.AllAreas)&&NavMesh.SamplePosition(b,out var to,1,NavMesh.AllAreas)&&
                    NavMesh.CalculatePath(from.position,to.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,"Portal desconectado: "+gate.id);
                bool blocked=Physics.CapsuleCast(a+Vector3.up*.5f,a+Vector3.up*1.5f,.4f,tangent,out var block,3,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                Assert(!blocked,"Vão bloqueado: "+gate.id+(blocked?" por "+AnimationUtility.CalculateTransformPath(block.collider.transform,dungeon.transform)+" bounds="+block.collider.bounds+" distance="+block.distance:""));
            }
            report.AppendLine("PASS: sete passagens internas abertas ao CharacterController e ao NavMesh.");
            var solids=dungeon.transform.Find("Walls").GetComponentsInChildren<BoxCollider>();
            foreach(var wall in solids.Take(20))
            {
                var normal=wall.transform.forward;
                var origin=wall.bounds.center-normal*2;
                Assert(Physics.Raycast(origin,normal,out var hit,4)&&hit.collider!=null,"Parede sem colisão física.");
            }
            report.AppendLine("PASS: amostra de vinte paredes com raycast físico. Originais conferidos separadamente por Git/hash.");
            var visibility=UnityEngine.Object.FindFirstObjectByType<DungeonVisibility>();
            var camera=visibility.cameraJogo;var cameraPosition=camera.transform.position;
            var front=solids.First(w=>w.bounds.center.z<-29);
            try
            {
                waves.jogador.transform.position=new Vector3(front.bounds.center.x,.08f,front.bounds.center.z+2);
                camera.transform.position=front.bounds.center-Vector3.forward*3+Vector3.up*2;
                var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                typeof(DungeonVisibility).GetMethod("Awake",flags).Invoke(visibility,null);
                typeof(DungeonVisibility).GetMethod("LateUpdate",flags).Invoke(visibility,null);
                typeof(DungeonVisibility).GetMethod("AtualizarFade",flags).Invoke(visibility,new object[]{visibility.duracaoFade});
                Assert(visibility.modulos.SelectMany(m=>m.renderers).Any(r=>r.forceRenderingOff),"Parede entre camera e jogador deve ser ocultada.");
                Assert(front.enabled,"Ocultacao nunca desabilita collider.");
                typeof(DungeonVisibility).GetMethod("OnDisable",flags).Invoke(visibility,null);
                Assert(!visibility.modulos.SelectMany(m=>m.renderers).Any(r=>r.forceRenderingOff),"Desativar deve restaurar renderers.");
                waves.jogador.transform.position=new Vector3(front.bounds.center.x,.08f,front.bounds.center.z+.8f);
                typeof(DungeonVisibility).GetField("updateAt",flags).SetValue(visibility,0f);
                typeof(DungeonVisibility).GetMethod("LateUpdate",flags).Invoke(visibility,null);
                typeof(DungeonVisibility).GetMethod("AtualizarFade",flags).Invoke(visibility,new object[]{visibility.duracaoFade});
                Assert(visibility.modulos.SelectMany(m=>m.renderers).Any(r=>r.forceRenderingOff),"Ocultacao deve funcionar junto a parede com esfera inicialmente sobreposta.");
                typeof(DungeonVisibility).GetMethod("OnDisable",flags).Invoke(visibility,null);
                report.AppendLine("PASS: ocultação dirigida entre câmera/jogador e restauração, preservando collider (métodos reais em Edit Mode).");
            }
            finally {camera.transform.position=cameraPosition;}
            report.AppendLine("\nNão equivale a teste humano: dash, grupos, tiros e visual exigem Play Mode. Duração/contagens reais de ondas não alteradas por estes testes.");
            File.WriteAllText("Docs/LevelDesign/DungeonChecks.md",report.ToString());
            Debug.Log("PASS DungeonChecks: "+checkedCells+" posições, spawns locais, portais e paredes.");
        }
        finally
        {
            waves.jogador.transform.position=original;cc.enabled=controller;waves.spawnPoints=savedPoints;data.Remove();
            if(opened&&!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);
        }
    }
    public static void Capture()
    {
        Run();
        var scene=EditorSceneManager.OpenScene(DungeonGenerator.Destination);
        var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();
        var rig=UnityEngine.Object.FindFirstObjectByType<CinemachineVirtualCamera>();
        camera.GetComponent<CinemachineBrain>().enabled=false;
        CaptureView(camera,"Overview",new Vector3(-1,50,4),Quaternion.Euler(90,0,0),40,1600,1500);
        foreach(var room in DungeonLayout.Read().rooms)
        {
            var rotation=rig.transform.rotation;
            var focus=room.Center+Vector3.up;
            CaptureView(camera,room.id,focus-rotation*Vector3.forward*24,rotation,9,1440,1000);
        }
        // Captures change only the loaded copy; never save the camera or scene.
        Debug.Log("Dungeon captures exported; scene not saved.");
    }
    static void CaptureView(Camera camera,string name,Vector3 position,Quaternion rotation,float ortho,int width,int height)
    {
        camera.transform.SetPositionAndRotation(position,rotation);camera.orthographic=true;camera.orthographicSize=ortho;
        var target=new RenderTexture(width,height,24);var texture=new Texture2D(width,height,TextureFormat.RGB24,false);
        var old=RenderTexture.active;var before=camera.targetTexture;
        try
        {
            camera.targetTexture=target;camera.Render();RenderTexture.active=target;
            texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();
            Directory.CreateDirectory("Docs/LevelDesign/Captures");File.WriteAllBytes("Docs/LevelDesign/Captures/"+name+".png",texture.EncodeToPNG());
        }
        finally{camera.targetTexture=before;RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(texture);}
    }
    static void Assert(bool value,string message){if(!value)throw new InvalidOperationException(message);}
}
