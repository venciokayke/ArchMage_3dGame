using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

public static class CreditsScrollChecks
{
    [MenuItem("Tools/Underdog/Check Credits Scroll (Edit Mode)")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Execute fora de Play Mode.");
        var definition=ScriptableObject.CreateInstance<GameDefinition>();
        var longLine=string.Join(" ",Enumerable.Repeat("colaboradores assets audio ferramentas KayKit",3));
        definition.creditos=string.Join("\n\n",Enumerable.Range(1,30).Select(i=>$"Créditos {i}: {longLine}"));
        var mage=CreateClass("Credits Check Mage");var warrior=CreateClass("Credits Check Warrior");
        definition.mago=mage.GetComponent<PlayerHp>();definition.guerreiro=warrior.GetComponent<PlayerHp>();
        var existingEventSystem=EventSystem.current;
        var flowObject=new GameObject("Credits Check Flow");var flow=flowObject.AddComponent<GameFlow>();flow.menu=true;flow.definicao=definition;
        var root=new GameObject("Credits Check UI",typeof(RectTransform));((RectTransform)root.transform).sizeDelta=new Vector2(1280,720);
        var ui=root.AddComponent<GameInterface>();ui.fluxo=flow;
        GameObject cameraObject=null;
        try
        {
            typeof(GameInterface).GetMethod("Start",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(ui,null);
            var credits=Find(ui.transform,"Credits");var home=Find(ui.transform,"MainMenu");
            var scroll=credits.GetComponentInChildren<ScrollRect>(true);Assert(scroll!=null&&scroll.vertical&&!scroll.horizontal,"ScrollRect vertical, sem eixo horizontal.");
            var surface=(RectTransform)credits.transform.Find("Surface");var scrollRect=(RectTransform)scroll.transform;
            var back=credits.GetComponentsInChildren<Button>(true).Single(button=>button.name=="Voltar");
            Assert(credits.transform.Find("Text")!=null&&credits.transform.Find("Text").parent==credits.transform&&!back.transform.IsChildOf(scroll.transform),"Título e botão Voltar permanecem fixos fora da rolagem.");
            Assert(scroll.viewport.GetComponent<RectMask2D>()!=null,"Viewport tem RectMask2D.");
            Assert(scroll.verticalScrollbar!=null&&scroll.verticalScrollbar.direction==Scrollbar.Direction.BottomToTop,"Barra vertical configurada.");
            var content=scroll.content;var textRect=(RectTransform)content.Find("CreditsText");var text=textRect.GetComponent<Text>();
            var fitter=content.GetComponent<ContentSizeFitter>();var layout=content.GetComponent<VerticalLayoutGroup>();
            Assert(text!=null&&text.alignment==TextAnchor.UpperCenter&&text.horizontalOverflow==HorizontalWrapMode.Wrap,"Texto centralizado, no topo e com quebra de linha.");
            Assert(fitter!=null&&fitter.horizontalFit==ContentSizeFitter.FitMode.Unconstrained&&fitter.verticalFit==ContentSizeFitter.FitMode.PreferredSize,"Altura do Content ajustada ao conteúdo, largura preservada pelos anchors.");
            Assert(layout!=null&&layout.padding.left==20&&layout.padding.right==20,"Margens horizontais de 20 px no Content.");
            Assert(content.anchorMin==new Vector2(0,1)&&content.anchorMax==new Vector2(1,1)&&content.pivot==new Vector2(.5f,1),"Content expande horizontalmente ancorado ao topo.");
            var show=typeof(GameInterface).GetMethod("Show",BindingFlags.Instance|BindingFlags.NonPublic);
            show.Invoke(ui,new object[]{credits});Assert(credits.activeSelf,"Abertura do painel de créditos.");
            Canvas.ForceUpdateCanvases();LayoutRebuilder.ForceRebuildLayoutImmediate(content);Canvas.ForceUpdateCanvases();
            Assert(scroll.viewport.rect.height>0&&content.rect.height>scroll.viewport.rect.height,$"Texto extenso aumenta conteúdo além do viewport (conteúdo {content.rect.height:0.##}, texto {text.preferredHeight:0.##}, viewport {scroll.viewport.rect.height:0.##}, largura {content.rect.width:0.##}).");
            scroll.verticalNormalizedPosition=1;scroll.OnScroll(new PointerEventData(EventSystem.current){scrollDelta=new Vector2(0,-1)});
            Assert(scroll.verticalNormalizedPosition<1,"A roda do mouse desloca o conteúdo.");
            scroll.verticalNormalizedPosition=0;Assert(scroll.verticalNormalizedPosition<0.01f,"Rolagem até o final.");
            back.onClick.Invoke();Assert(home.activeSelf&&!credits.activeSelf,"Botão Voltar retorna ao menu.");
            show.Invoke(ui,new object[]{credits});Assert(scroll.verticalNormalizedPosition>0.99f,"Reabertura reinicia no topo.");
            CheckResolution(root,surface,scroll,content,textRect,1280,720);
            if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)
            {
                cameraObject=new GameObject("Credits Check Camera");var camera=cameraObject.AddComponent<Camera>();camera.orthographic=true;
                camera.orthographicSize=5;camera.transform.position=new Vector3(0,0,-10);camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=new Color(.025f,.03f,.05f);
                var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
                foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1920,1080),new Vector2Int(2560,1440)})
                    CaptureResolution(root,surface,scroll,content,textRect,camera,size);
            }
            Debug.Log("PASS Credits Scroll: anchors, largura, margens, recorte, roda/barra, 1280/1920/2560, posição inicial e retorno.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(flowObject);
            if(cameraObject!=null)UnityEngine.Object.DestroyImmediate(cameraObject);
            UnityEngine.Object.DestroyImmediate(mage);UnityEngine.Object.DestroyImmediate(warrior);UnityEngine.Object.DestroyImmediate(definition);
            if(existingEventSystem==null&&EventSystem.current!=null)UnityEngine.Object.DestroyImmediate(EventSystem.current.gameObject);
        }
    }

    static GameObject CreateClass(string name)
    {
        var item=new GameObject(name);item.AddComponent<Vida>();item.AddComponent<PlayerMovement>();item.AddComponent<PlayerHp>();return item;
    }
    static GameObject Find(Transform root,string name)
    {for(int i=0;i<root.childCount;i++){var child=root.GetChild(i);if(child.name==name)return child.gameObject;var nested=Find(child,name);if(nested!=null)return nested;}return null;}
    static void CheckResolution(GameObject root,RectTransform surface,ScrollRect scroll,RectTransform content,RectTransform text,int width,int height)
    {
        Canvas.ForceUpdateCanvases();LayoutRebuilder.ForceRebuildLayoutImmediate(content);content.GetComponent<ContentSizeFitter>().SetLayoutVertical();Canvas.ForceUpdateCanvases();
        scroll.verticalNormalizedPosition=1;scroll.Rebuild(CanvasUpdate.PostLayout);
        var rootRect=(RectTransform)root.transform;var rootBounds=rootRect.rect;
        var surfaceBounds=RelativeRect(rootRect,surface);var scrollBounds=RelativeRect(rootRect,(RectTransform)scroll.transform);
        var viewportBounds=RelativeRect((RectTransform)scroll.transform,scroll.viewport);
        var trackBounds=RelativeRect((RectTransform)scroll.transform,(RectTransform)scroll.verticalScrollbar.transform);var textInContent=RelativeRect(content,text);
        var contentBounds=RelativeRect(scroll.viewport,content);var textBounds=RelativeRect(content,text);var label=text.GetComponent<Text>();
        Assert(Contains(rootBounds,surfaceBounds)&&Contains(surfaceBounds,scrollBounds),$"{width}x{height}: painel e ScrollRect dentro dos limites.");
        Assert(Contains(((RectTransform)scroll.transform).rect,viewportBounds)&&Contains(((RectTransform)scroll.transform).rect,trackBounds),$"{width}x{height}: Viewport e barra dentro do ScrollRect.");
        Assert(trackBounds.xMin>=viewportBounds.xMax&&Mathf.Abs(contentBounds.width-scroll.viewport.rect.width)<1,$"{width}x{height}: barra ao lado e Content limitado à largura do Viewport.");
        Assert(textBounds.xMin>=content.rect.xMin+19&&textBounds.xMax<=content.rect.xMax-19,$"{width}x{height}: texto respeita margens internas.");
        Assert(textInContent.yMax<=content.rect.yMax-17&&textInContent.yMin>=content.rect.yMin+17,$"{width}x{height}: CreditsText está posicionado dentro do Content.");
        Assert(textBounds.width<scroll.viewport.rect.width&&label.preferredHeight>label.fontSize*100&&content.rect.height>scroll.viewport.rect.height,$"{width}x{height}: linhas extensas quebram dentro da largura e rolam verticalmente.");
        Assert(scroll.verticalScrollbar.value>.99f,$"{width}x{height}: indicador da barra coincide com o início do conteúdo.");
    }
    static Rect RelativeRect(RectTransform parent,RectTransform child)
    {
        var corners=new Vector3[4];child.GetWorldCorners(corners);var a=parent.InverseTransformPoint(corners[0]);var b=parent.InverseTransformPoint(corners[2]);
        return Rect.MinMaxRect(Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y));
    }
    static bool Contains(Rect outer,Rect inner)=>inner.xMin>=outer.xMin-1&&inner.yMin>=outer.yMin-1&&inner.xMax<=outer.xMax+1&&inner.yMax<=outer.yMax+1;
    static void CaptureResolution(GameObject root,RectTransform surface,ScrollRect scroll,RectTransform content,RectTransform text,Camera camera,Vector2Int size)
    {
        var target=new RenderTexture(size.x,size.y,24,RenderTextureFormat.ARGB32);var image=new Texture2D(size.x,size.y,TextureFormat.RGB24,false);
        var canvas=root.GetComponent<Canvas>();var scaler=root.GetComponent<CanvasScaler>();var oldScale=scaler.uiScaleMode;var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;
        try
        {
            target.Create();camera.targetTexture=target;scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            CheckResolution(root,surface,scroll,content,text,size.x,size.y);camera.Render();RenderTexture.active=target;
            image.ReadPixels(new Rect(0,0,size.x,size.y),0,0);image.Apply();Directory.CreateDirectory("Temp/CreditsScrollCaptures");
            File.WriteAllBytes($"Temp/CreditsScrollCaptures/{size.x}x{size.y}.png",image.EncodeToPNG());
        }
        finally
        {
            scaler.uiScaleMode=oldScale;camera.targetTexture=oldTarget;RenderTexture.active=oldActive;target.Release();
            UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(target);
        }
    }
    static void Assert(bool value,string message){if(!value)throw new InvalidOperationException(message);}
}
