using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DungeonAssetCatalog
{
    public const string DirectoryPath = "Docs/LevelDesign";
    [Serializable] public class Entry
    {
        public string name, path, guid, category;
        public Vector3 size, center;
    }
    [Serializable] public class Catalog { public Entry[] entries; }

    [MenuItem("Tools/Underdog/Dungeon/1 - Export Asset Catalog")]
    public static void Export()
    {
        Directory.CreateDirectory(DirectoryPath);
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var entries = AssetDatabase.FindAssets("t:Model", new[] { "Assets" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.Contains("fbx(unity)/") && p.IndexOf("Dungeon", StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(p => p, StringComparer.Ordinal).Select(path =>
                {
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var item = (GameObject)PrefabUtility.InstantiatePrefab(asset, preview);
                    try
                    {
                        var bounds = BoundsOf(item);
                        return new Entry { name = asset.name, path = path, guid = AssetDatabase.AssetPathToGUID(path),
                            category = Category(asset.name), size = bounds.size, center = bounds.center };
                    }
                    finally { UnityEngine.Object.DestroyImmediate(item); }
                }).ToArray();
            if (entries.Length == 0) throw new InvalidOperationException("Nenhum modelo Dungeon importado encontrado via AssetDatabase.");
            File.WriteAllText(DirectoryPath + "/KayKitCatalog.json", JsonUtility.ToJson(new Catalog { entries = entries }, true));
            var csv = new StringBuilder("category,name,path,guid,width,height,depth,centerX,centerY,centerZ\n");
            foreach (var e in entries)
                csv.AppendLine(string.Join(",", new[] {e.category, e.name, e.path, e.guid,
                    F(e.size.x), F(e.size.y), F(e.size.z), F(e.center.x), F(e.center.y), F(e.center.z)}));
            File.WriteAllText(DirectoryPath + "/KayKitCatalog.csv", csv.ToString());
            Debug.Log("Dungeon catalog: " + entries.Length + " modelos medidos pelo AssetDatabase; " + DirectoryPath);
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
    }

    public static Bounds BoundsOf(GameObject item)
    {
        var renderers = item.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) throw new InvalidOperationException("Modelo sem renderer: " + item.name);
        var bounds = renderers[0].bounds;
        foreach (var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds);
        return bounds;
    }
    static string F(float n) => n.ToString("0.####", CultureInfo.InvariantCulture);
    static string Category(string name)
    {
        if (name.StartsWith("floor") || name.StartsWith("stairs") || name.StartsWith("ceiling")) return "Surfaces";
        if (name.StartsWith("wall") || name.StartsWith("column") || name.StartsWith("pillar") || name.StartsWith("barrier")) return "Architecture";
        if (name.StartsWith("torch") || name.StartsWith("candle")) return "Lighting";
        return "Props";
    }
}
