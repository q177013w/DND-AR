// Assets/Scripts/Game/HeroData.cs
using UnityEngine;

[CreateAssetMenu(menuName = "Black Bell/Hero")]
public class HeroData : ScriptableObject
{
    public int id;
    public string title;
    public string skill;

    public int hp;
    public int ac;
    public int damageDie;
    public int range;
    public int initiative;

    public string Description()
    {
        return id switch
        {
            0 => "2d8+4 урона вблизи",
            1 => "2d6 всем врагам в радиусе 2 клеток от цели",
            2 => "3d6+3 урона вблизи",
            3 => "Лечение союзника на 2d8+4 HP",
            4 => "Два выстрела по 1d8+3",
            5 => "2d8+2 урона и лечение себя на 1d6",
            _ => ""
        };
    }
}
