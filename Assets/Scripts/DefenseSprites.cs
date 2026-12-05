using System;
using System.Collections.Generic;
using UnityEngine;

internal static class DefenseSprites
{
    private static readonly Dictionary<string, Sprite[]> Sheets = new();
    private static readonly string[] IdleSheets = { "FairyIdle", "Elf", "SnakeIdle" };
    private static readonly string[] AttackSheets = { "FairyAttack", "Elf", "SnakeAttack" };
    private static readonly string[] ProjectileSheets = { "Seed", "Ice", "Fire" };

    public static Sprite[] Idle(TowerRole role) => Load(IdleSheets[(int)role]);
    public static Sprite[] Attack(TowerRole role) => Load(AttackSheets[(int)role]);
    public static Sprite Projectile(TowerRole role) => Load(ProjectileSheets[(int)role])[0];
    public static Sprite Burst => Load("Burst")[0];

    public static Sprite[] Load(string name)
    {
        if (!Sheets.TryGetValue(name, out Sprite[] frames))
        {
            frames = Resources.LoadAll<Sprite>("Defense/" + name);
            Array.Sort(frames, (left, right) => string.CompareOrdinal(left.name, right.name));
            Sheets.Add(name, frames);
        }
        return frames;
    }

    public static void Draw(Rect area, Sprite sprite)
    {
        Rect pixels = sprite.rect;
        Texture2D texture = sprite.texture;
        GUI.DrawTextureWithTexCoords(area, texture, new Rect(
            pixels.x / texture.width, pixels.y / texture.height,
            pixels.width / texture.width, pixels.height / texture.height));
    }
}
