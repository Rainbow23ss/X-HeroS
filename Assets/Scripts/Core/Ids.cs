namespace XHeroS.Core
{
    // Shared vocabulary. Order is part of the save format and of the art file names: never reorder.
    public enum Element { Fire, Ice, Lightning, Wind, Earth, Water, Light, Shadow }
    public enum Difficulty { Normal, Heroic, Mythic }
    public enum Rarity { Common, Fine, Rare, Epic, Legendary }
    public enum Role { Attack, Defense, Health, Support }
    public enum StatId { Hp, Atk, Def, Spd, Crit, CritDmg, Acc, Res }
    public enum GearSlot { Weapon, Helm, Shield, Gloves, Armor, Boots }
    public enum SetId { Life, Offense, Defense, Speed, Keen, Focus, Ward, Cruel, Savage, Leech, Riposte, Regen, Stun, Aegis }
    public enum StoneId { Green, Ancient, Sacred, Sun, Moon, Twin, Star }
}
