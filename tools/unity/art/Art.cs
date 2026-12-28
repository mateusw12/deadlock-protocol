using UnityEditor; using Deadlock.Editor.Art;
/// <summary>Porta de entrada para u.sh script run: --entry Art.Run --args '["textures", 0, 12]'.</summary>
public static class Art
{
    public static string Run(string step, int from, int count)
    {
        switch (step)
        {
            case "refresh": AssetDatabase.Refresh(); return "ok";
            case "textures": return ArtTextures.Batch(from, count);
            case "surfaces": return ArtBuilder.Surfaces();
            case "props": return ArtBuilder.Props();
            case "built": return ArtBuilder.Built();
            case "attachments": return ArtBuilder.Built("attachments/") + "; " + ArtBuilder.Built("attachmentsWorld/");
            case "guns": return ArtBuilder.Weapons(new[] { "lever", "smg", "pdw", "carbine", "bullpup", "battle", "scout", "dmr", "marksman", "precision", "shotgun", "pump", "drum", "lmg", "pistol", "autopistol", "revolver", "antimat", "magnum", "grease", "sawnoff", "support", "silent", "machete" }); // só o modelo mudou
            case "weapons": return ArtBuilder.Weapons();
            default: return "passo desconhecido";
        }
    }
}
