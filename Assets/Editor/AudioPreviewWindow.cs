using UnityEditor;
using UnityEngine;

public class AudioPreviewWindow : EditorWindow
{
    GameAudioCatalog catalog;int selected;Editor clipEditor;
    [MenuItem("Tools/Underdog/Audio/Preview Sounds")]
    static void Open(){GetWindow<AudioPreviewWindow>("Underdog Audio");}
    void OnGUI()
    {
        catalog=(GameAudioCatalog)EditorGUILayout.ObjectField("Catálogo",catalog!=null?catalog:AssetDatabase.LoadAssetAtPath<GameAudioCatalog>(AudioSetup.CatalogPath),typeof(GameAudioCatalog),false);
        if(catalog==null||catalog.effects==null)return;
        var labels=System.Array.ConvertAll(catalog.effects,e=>e.cue.ToString());int choice=EditorGUILayout.Popup("Evento",Mathf.Clamp(selected,0,labels.Length-1),labels);
        if(choice!=selected&&clipEditor!=null){DestroyImmediate(clipEditor);clipEditor=null;}selected=choice;
        var cue=catalog.effects[selected];EditorGUILayout.LabelField("Categoria",cue.bus.ToString());EditorGUILayout.LabelField("Volume",cue.volume.ToString("0.00"));EditorGUILayout.LabelField("Pitch",cue.pitch.ToString());
        foreach(var clip in cue.clips)
            if(GUILayout.Button(clip.name)){if(clipEditor!=null)DestroyImmediate(clipEditor);clipEditor=Editor.CreateEditor(clip);}
        if(clipEditor!=null&&clipEditor.HasPreviewGUI())
        {EditorGUILayout.LabelField("Prévia nativa do Editor (sem Mixer do jogo)");clipEditor.OnPreviewSettings();clipEditor.OnInteractivePreviewGUI(GUILayoutUtility.GetRect(100,150),EditorStyles.helpBox);}
        if(Application.isPlaying&&GUILayout.Button("Ouvir evento pelo sistema do jogo"))
        {Vector3 point=Vector3.zero;foreach(var ear in Object.FindObjectsOfType<AudioListener>())if(ear.enabled){point=ear.transform.position;break;}UnderdogAudio.Play(cue.cue,point);}
        if(!Application.isPlaying)EditorGUILayout.HelpBox("Use os controles de prévia nativos acima. Para ouvir pitch/volume/Mixer e sons 3D do jogo, entre em Play e use o botão de evento. Ajuste o catálogo pelo Inspector.",MessageType.Info);
    }
    void OnDisable(){if(clipEditor!=null)DestroyImmediate(clipEditor);}
}
