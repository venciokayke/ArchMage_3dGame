using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Caminhos antigos dos geradores continuam resolvendo os mesmos prefabs organizados.
public static class PrefabAssets
{
    public const string Mage="Assets/Prefabs/Players/Mage.prefab";
    public const string Warrior="Assets/Prefabs/Players/Warrior.prefab";
    public static string PathFor(string path)
    {
        if(string.IsNullOrEmpty(path)||!path.EndsWith(".prefab",StringComparison.OrdinalIgnoreCase))return path;
        path=path.Replace('\\','/');string name=Path.GetFileName(path);
        if(path=="Assets/Prefabs/Mage.prefab")return Mage;
        if(path=="Assets/Prefabs/Warrior.prefab")return Warrior;
        if(path=="Assets/Prefabs/Camera_Principal.prefab")return "Assets/Prefabs/Cameras/"+name;
        if(!path.StartsWith("Assets/Generated/",StringComparison.Ordinal))return path;
        string relative=path.Substring("Assets/Generated/".Length),folder=relative.Split('/')[0];
        string category="Archive/Generated/"+Path.GetDirectoryName(relative).Replace('\\','/');
        if(folder=="UnderdogSurvival")
            category=name=="Melee.prefab"||name=="Fast.prefab"||name=="Ranged.prefab"?"Enemies/Common":
                name=="Primary.prefab"||name=="Burst.prefab"||name=="EnemyShot.prefab"?"Spells/Survival":"Effects/Survival";
        else if(folder=="GameplayBalance")category=name=="HealthHeart.prefab"?"Pickups":name=="ArcaneImpact.prefab"?"Effects/Mage":"Spells/Mage";
        else if(folder=="HealingFeedback")category="Effects/Healing";
        else if(folder=="MageThreats")category=name=="EnemyExplosive.prefab"?"Spells/Enemies":"Effects/Enemies";
        else if(folder=="FinalEncounters")category=relative.Contains("/StageGuardians/")?"Enemies/Guardians":name=="EliteArrival.prefab"?"Effects/Encounters":"Enemies/Elites";
        else if(name=="MageBurst.prefab")category="Spells/Mage";
        else if(name=="SwordSweep.prefab"||name=="WarriorImpact.prefab")category="Effects/Variants/"+folder;
        return "Assets/Prefabs/"+category+"/"+name;
    }
    public static void Folder(string path)
    {
        path=path.Replace('\\','/');if(AssetDatabase.IsValidFolder(path))return;
        if(!path.StartsWith("Assets/",StringComparison.Ordinal))throw new InvalidOperationException("Pasta fora de Assets: "+path);
        string parent=Path.GetDirectoryName(path).Replace('\\','/');Folder(parent);AssetDatabase.CreateFolder(parent,Path.GetFileName(path));
    }
    public static T Load<T>(string path)where T:UnityEngine.Object=>AssetDatabase.LoadAssetAtPath<T>(PathFor(path));
    public static GameObject Contents(string path)=>PrefabUtility.LoadPrefabContents(PathFor(path));
    public static GameObject Save(GameObject root,string path)
    {path=PathFor(path);Folder(Path.GetDirectoryName(path));return PrefabUtility.SaveAsPrefabAsset(root,path);}
    public static bool Copy(string source,string destination)
    {destination=PathFor(destination);Folder(Path.GetDirectoryName(destination));return AssetDatabase.CopyAsset(PathFor(source),destination);}
}
