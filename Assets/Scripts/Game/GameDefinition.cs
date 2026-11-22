using UnityEngine;

[CreateAssetMenu(menuName="Underdog/Game Definition")]
public class GameDefinition : ScriptableObject
{
    public Sprite logo;
    public string cenaMenu;
    public string cenaArena;
    public PlayerHp mago;
    public PlayerHp guerreiro;
    [TextArea] public string creditos="Assets: KayKit\nEquipe: configure os créditos no GameDefinition.";
}
