using UnityEngine;

// Sonidos y texturas sueltos de efectos (Assets/Resources/Fx). Antes se generaban con código.
public static class FxAssets
{
    public static AudioClip Clip(string name) => Resources.Load<AudioClip>("Fx/" + name);
    public static Texture2D Texture(string name) => Resources.Load<Texture2D>("Fx/" + name);
    public static Sprite Sprite(string name) => Resources.Load<Sprite>("Fx/" + name);

    private static Sprite white;
    // Sprite blanco liso para paneles y barras de la interfaz.
    public static Sprite White => white != null ? white
        : white = UnityEngine.Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
}
