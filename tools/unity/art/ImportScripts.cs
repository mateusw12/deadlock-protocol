using UnityEditor;
/// <summary>Importa só os scripts de Editor/Art, por caminho: sem varredura do projeto.</summary>
public static class ImportScripts
{
    public static string Run()
    {
        AssetDatabase.ImportAsset("Assets/Deadlock/Editor/Art", ImportAssetOptions.ImportRecursive);
        return "importado: Assets/Deadlock/Editor/Art";
    }
}
