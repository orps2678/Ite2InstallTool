using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using ITE2ToolLib.Models;

namespace ITE2ToolLib.Managers
{
    public static class DllManager
    {
        /// <summary>
        /// 從多個資料夾收集 DLL 檔案資訊
        /// </summary>
        public static List<DllInfo> CollectDllInfoFromFolders(List<string> folderPaths)
        {
            return folderPaths
                .Where(Directory.Exists)
                .SelectMany(GetDllFilesFromFolder)
                .Select(TryGetDllInfo)
                .Where(info => info != null)
                .ToList();
        }

        /// <summary>
        /// 從單一資料夾收集 DLL 和 EXE 檔案資訊
        /// </summary>
        public static List<DllInfo> CollectDllAndExeInfoFromFolder(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
                return new List<DllInfo>();

            try
            {
                return Directory.GetFiles(folderPath, "*.dll", SearchOption.AllDirectories)
                    .Concat(Directory.GetFiles(folderPath, "*.exe", SearchOption.AllDirectories))
                    .Select(TryGetDllInfo)
                    .Where(info => info != null)
                    .ToList();
            }
            catch (UnauthorizedAccessException)
            {
                return new List<DllInfo>();
            }
        }

        /// <summary>
        /// 收集指定資料夾中的設定檔 (.config, .xml, .json)
        /// </summary>
        public static List<(string file, string baseFolder)> CollectConfigFiles(List<string> folders)
        {
            var configExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".config", ".xml", ".json"
            };

            return folders
                .Where(baseFolder => Directory.Exists(baseFolder))
                .SelectMany(baseFolder =>
                    Directory.GetFiles(baseFolder, "*.*", SearchOption.AllDirectories)
                        .Where(file => configExtensions.Contains(Path.GetExtension(file)))
                        .Select(file => (file, baseFolder))
                ).ToList();
        }

        /// <summary>
        /// 將設定檔打包成 ZIP
        /// </summary>
        public static void CreateConfigZip(string zipPath, List<(string file, string baseFolder)> configFiles)
        {
            if (File.Exists(zipPath))
                File.Delete(zipPath);

            using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                foreach (var (file, baseFolder) in configFiles)
                {
                    string relativePath = file.Substring(baseFolder.Length)
                        .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    string baseFolderName = Path.GetFileName(
                        baseFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                    string entryName = Path.Combine(baseFolderName, relativePath);
                    archive.CreateEntryFromFile(file, entryName);
                }
            }
        }

        private static IEnumerable<string> GetDllFilesFromFolder(string folderPath)
        {
            try
            {
                return Directory.GetFiles(folderPath, "*.dll", SearchOption.AllDirectories);
            }
            catch (UnauthorizedAccessException)
            {
                return Enumerable.Empty<string>();
            }
        }

        private static DllInfo TryGetDllInfo(string filePath)
        {
            try
            {
                var versionInfo = FileVersionInfo.GetVersionInfo(filePath);
                return new DllInfo
                {
                    FileName = Path.GetFileName(filePath),
                    Version = versionInfo.FileVersion,
                    ReleaseDate = File.GetLastWriteTime(filePath),
                    FilePath = filePath
                };
            }
            catch (IOException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
        }
    }
}
