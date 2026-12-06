#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static class SaveTools
{
    private static string SavePath =>
        Path.Combine(Application.persistentDataPath, "savegame.json");

    [MenuItem("Blockeons/Apagar Save")]
    public static void DeleteSave()
    {
        if (File.Exists(SavePath))
        {
            File.Delete(SavePath);
            Debug.Log("Save apagado: " + SavePath);
        }
        else
        {
            Debug.Log("Nenhum save encontrado em: " + SavePath);
        }
    }

    [MenuItem("Blockeons/Abrir Pasta do Save")]
    public static void OpenSaveFolder()
    {
        EditorUtility.RevealInFinder(SavePath);
    }
}
#endif