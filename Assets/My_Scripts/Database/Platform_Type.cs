using Reward;
using UnityEngine;



[CreateAssetMenu(fileName ="Testplatform_type" ,menuName = "Testplatform_type/Fruit_type")]
public class Platform_Type :ScriptableObject
{
    public string FruitName;
    public Color tileColor = Color.white;
    public Sprite icon;
    public GameObject Fruit;
}
