using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class DialogueLine
{
    public string characterName;
    [TextArea(3, 10)]
    public string dialogue;
    public Sprite backgroundSprite;
    public PortraitSlot portraitSlot = PortraitSlot.None;
    public Sprite centerSprite;
    public Sprite leftSprite;
    public Sprite rightSprite;
    public Sprite bottomSprite;
    public Sprite bubbleSprite;
    public AudioClip soundEffect;
}

public enum PortraitSlot
{
    None,    // Tidak ada sprite (POV first-person Rian / narasi)
    Center,  // Sprite di tengah layar (Kakek / komponen IoT)
    Left,    // Sprite di sisi kiri layar
    Right,   // Sprite di sisi kanan layar
    Bottom   // Sprite di bawah layar (RSC di tangan)
}

public enum KakekExpression
{
    Default,
    Lelah,     // Char_Kakek_Lelah
    Khawatir,  // Char_Kakek_Khawatir
    Bingung,   // Char_Kakek_Bingung
    Kecewa     // Char_Kakek_Kecewa
}