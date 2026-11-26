using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.IO.Compression;

public class SnapshotTool
{
    [MenuItem("Tools/Gerar Snapshot para o Professor")]
    public static void CreateSnapshot()
    {
        // O Application.dataPath é a pasta Assets. O diretório do projeto é um nível acima.
        string projectPath = Path.GetDirectoryName(Application.dataPath);
        string timeStamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string zipFileName = $"AIStart_Snapshot_{timeStamp}.zip";
        string zipFilePath = Path.Combine(projectPath, zipFileName);

        // Pastas padrão da Unity que deixam o projeto pesado e não precisam ser enviadas
        string[] foldersToIgnore = { "Library", "Logs", "obj", "Temp", ".vs", "Builds", "UserSettings" };
        
        // Pasta temporária para copiar os arquivos antes de zipar
        string tempFolderPath = Path.Combine(Path.GetTempPath(), $"AIStart_Snapshot_{timeStamp}");

        try
        {
            EditorUtility.DisplayProgressBar("Criando Snapshot", "Copiando arquivos do projeto...", 0.3f);
            
            Directory.CreateDirectory(tempFolderPath);
            CopyDirectory(projectPath, tempFolderPath, foldersToIgnore);

            EditorUtility.DisplayProgressBar("Criando Snapshot", "Compactando o projeto (.zip)...", 0.7f);
            
            if (File.Exists(zipFilePath)) File.Delete(zipFilePath);
            ZipFile.CreateFromDirectory(tempFolderPath, zipFilePath, System.IO.Compression.CompressionLevel.Optimal, false);

            EditorUtility.ClearProgressBar();
            
            // Abre a pasta no Windows selecionando o arquivo gerado
            EditorUtility.RevealInFinder(zipFilePath);
            
            UnityEngine.Debug.Log($"[SnapshotTool] Snapshot gerado com sucesso: {zipFilePath}");
        }
        catch (Exception e)
        {
            EditorUtility.ClearProgressBar();
            UnityEngine.Debug.LogError($"[SnapshotTool] Erro ao gerar snapshot: {e.Message}");
            EditorUtility.DisplayDialog("Erro", $"Houve um erro ao gerar o zip:\n{e.Message}", "OK");
        }
        finally
        {
            // Apaga a cópia temporária para não ocupar espaço no disco
            if (Directory.Exists(tempFolderPath))
            {
                Directory.Delete(tempFolderPath, true);
            }
        }
    }

    // Função recursiva para copiar pastas e arquivos, ignorando as listas proibidas
    static void CopyDirectory(string sourceDir, string destinationDir, string[] ignoreFolders)
    {
        var dir = new DirectoryInfo(sourceDir);
        if (!dir.Exists) return;

        Directory.CreateDirectory(destinationDir);

        foreach (FileInfo file in dir.GetFiles())
        {
            // Ignora outros arquivos .zip (para evitar colocar um snapshot antigo dentro do novo)
            if (file.Extension.Equals(".zip", StringComparison.OrdinalIgnoreCase)) continue;
            
            file.CopyTo(Path.Combine(destinationDir, file.Name));
        }

        foreach (DirectoryInfo subDir in dir.GetDirectories())
        {
            bool ignore = false;
            foreach (string ignoreName in ignoreFolders)
            {
                if (subDir.Name.Equals(ignoreName, StringComparison.OrdinalIgnoreCase))
                {
                    ignore = true;
                    break;
                }
            }

            if (!ignore)
            {
                CopyDirectory(subDir.FullName, Path.Combine(destinationDir, subDir.Name), ignoreFolders);
            }
        }
    }
}
