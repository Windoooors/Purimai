using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GihanSoft.String;
using TinyPinyin;
using UnityEngine;
using Logger = Logging.Logger;

namespace UI.LevelSelection
{
    public static class MaidataManager
    {
        public static readonly List<MaidataReferenceCountPair> MaidataList = new();

        public static (LevelListItemData[], CategoryData[]) GetLevelListItemData(
            LevelSelectionManager.SortingRules rule, string searchQuery = null)
        {
            var searchTokens = ParseSearchTokens(searchQuery);
            var sourceList = searchTokens.Length > 0
                ? MaidataList.Where(x => MatchesSearchTokens(x.Maidata, searchTokens)).ToList()
                : MaidataList;

            var groups = new List<((MaidataReferenceCountPair, int)[], string)>();

            switch (rule)
            {
                case LevelSelectionManager.SortingRules.Difficulty:
                    var difficultyStringHashSet = new HashSet<string>();

                    foreach (var maidata in sourceList)
                    foreach (var chart in maidata.Maidata.Charts)
                        difficultyStringHashSet.Add(chart.DifficultyString);

                    var sortedCustomizedDifficultyNames = difficultyStringHashSet.ToList();
                    sortedCustomizedDifficultyNames.Sort((x, y) =>
                        new NaturalComparer().Compare(x, y));

                    AddGroupByDifficulty(sortedCustomizedDifficultyNames.ToArray());

                    break;
                default:
                case LevelSelectionManager.SortingRules.Alphabet:
                    var groupNames = new HashSet<string>();

                    foreach (var maidata in sourceList)
                    {
                        var firstCharacterIsLetterOrDigit = char.IsLetterOrDigit(maidata.Maidata.Title[0]);
                        var firstCharacterIsInChinese =
                            PinyinHelper.IsChinese(maidata.Maidata.Title[0]);
                        var pinyinOfFirstCharacter =
                            PinyinHelper.GetPinyin(maidata.Maidata.Title[0]);

                        if (firstCharacterIsInChinese)
                        {
                            groupNames.Add(pinyinOfFirstCharacter.ToUpper()[0].ToString());
                        }
                        else if (firstCharacterIsLetterOrDigit)
                        {
                            var firstLetter = maidata.Maidata.Title.ToUpper()[0].ToString();
                            groupNames.Add(firstLetter == "" ? maidata.Maidata.Title[0].ToString() : firstLetter);
                        }
                    }

                    var sortedGroupNames = groupNames.ToList();
                    sortedGroupNames.Sort((x, y) => new NaturalComparer().Compare(x, y));

                    sortedGroupNames.Add("Misc");

                    AddGroupByAbcd(sortedGroupNames.ToArray());

                    break;
            }


            var listItemDataList = new List<LevelListItemData>();
            var categoryDataList = new List<CategoryData>();
            foreach (var group in groups)
            {
                var category = new CategoryData
                {
                    CategoryNameEntryString = group.Item2
                };

                categoryDataList.Add(category);

                var isFirst = true;

                foreach (var item in group.Item1)
                {
                    var data = new LevelListItemData
                    {
                        MaidataReferenceCountPair = item.Item1,
                        DifficultyIndex = item.Item2,
                        Category = category
                    };

                    listItemDataList.Add(data);

                    if (isFirst)
                    {
                        isFirst = false;
                        category.FirstItem = data;
                    }
                }
            }

            return (listItemDataList.ToArray(), categoryDataList.ToArray());

            void AddGroupByAbcd(string[] keys)
            {
                foreach (var key in keys)
                {
                    var alphabetGroup = key switch
                    {
                        "Misc" => sourceList.Where(x =>
                            !char.IsLetterOrDigit(x.Maidata.Title[0])
                        ).Select(x => (x, 0)).ToList(),
                        _ =>
                            sourceList.Where(x =>
                                x.Maidata.Title.ToUpper()[0].ToString() == key ||
                                PinyinHelper.GetPinyin(x.Maidata.Title[0]).ToUpper()[0]
                                    .ToString() ==
                                key).Select(x => (x, 0)).ToList()
                    };

                    if (alphabetGroup.Count == 0)
                        continue;

                    alphabetGroup.Sort((x, y) =>
                        new NaturalComparer().Compare(x.Item1.Maidata.Title, y.Item1.Maidata.Title));

                    groups.Add((alphabetGroup.ToArray(), key));
                }
            }

            void AddGroupByDifficulty(string[] keys)
            {
                foreach (var difficultyName in keys)
                {
                    var difficultyGroup = new List<(MaidataReferenceCountPair, int)>();

                    foreach (var maidata in sourceList)
                    foreach (var chart in maidata.Maidata.Charts)
                        if (chart.DifficultyString == difficultyName)
                            difficultyGroup.Add((maidata, chart.DifficultyIndex));

                    if (difficultyGroup.Count == 0)
                        continue;

                    difficultyGroup.Sort((x, y) =>
                        new NaturalComparer().Compare(x.Item1.Maidata.Title, y.Item1.Maidata.Title));

                    groups.Add((difficultyGroup.ToArray(), difficultyName));
                }
            }
        }

        private static string[] ParseSearchTokens(string searchQuery)
        {
            return string.IsNullOrWhiteSpace(searchQuery)
                ? Array.Empty<string>()
                : searchQuery.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        }

        private static bool MatchesSearchTokens(Maidata maidata, string[] tokens)
        {
            return tokens.All(token =>
                ContainsIgnoreCase(maidata.Title, token) ||
                ContainsIgnoreCase(maidata.Artist, token));
        }

        private static bool ContainsIgnoreCase(string source, string value)
        {
            return !string.IsNullOrEmpty(source) &&
                   source.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static async Task LoadAsync(IProgress<LoadProgressReport> progress = null, bool clear = false)
        {
            if (MaidataList.Count != 0 && !clear)
                return;

            MaidataList.Clear();
            Logger.LogInfo("Loading simai metadata.");

            var basePath = Application.persistentDataPath;

            await Task.Run(() =>
            {
#if !UNITY_EDITOR
            try
            {
#endif
                var path = Path.Combine(basePath, "Charts/");

                if (!Directory.Exists(path))
                    Directory.CreateDirectory(path);

                var directories = Directory.GetDirectories(path);
                var totalCount = directories.Length;

                for (var i = 0; i < totalCount; i++)
                {
                    var levelPath = directories[i];
                    var folderName = Path.GetFileName(levelPath);

                    if (!TryCreateMaidata(levelPath, out var maidata))
                        continue;

                    MaidataList.Add(new MaidataReferenceCountPair
                    {
                        Maidata = maidata,
                        Referenced = false
                    });

                    progress?.Report(new LoadProgressReport
                    {
                        Current = i + 1,
                        Total = totalCount,
                        Message = folderName
                    });
                }
#if !UNITY_EDITOR
            }
            catch (Exception ex)
            {
                Logger.LogError($"{ex.Message} Stack Trace: {ex.StackTrace}");
            }
#endif
            });

#if !UNITY_EDITOR
            try
            {
#endif
            UIManager.Instance.UpdateTMPAtlas(Maidata.UsedCharacters.ToArray());
#if !UNITY_EDITOR
            }
            catch (Exception ex)
            {
                Logger.LogError($"{ex.Message} Stack Trace: {ex.StackTrace}");
            }
#endif

            Logger.LogInfo($"Simai metadata loading completed. Found {MaidataList.Count} chart(s).");
        }

        public static async Task LoadDirectoriesAsync(IReadOnlyList<string> chartDirectories)
        {
            if (chartDirectories == null || chartDirectories.Count == 0)
                return;

            var loadedItems = await Task.Run(() =>
            {
                var result = new List<Maidata>();
                foreach (var levelPath in chartDirectories)
                    try
                    {
                        if (TryCreateMaidata(levelPath, out var maidata))
                            result.Add(maidata);
                    }
                    catch (Exception ex)
                    {
                        Logger.LogError($"{ex.Message} Stack Trace: {ex.StackTrace}");
                    }

                return result;
            });

            if (loadedItems.Count == 0)
                return;

            foreach (var maidata in loadedItems)
            {
                var existingIndex = MaidataList.FindIndex(x =>
                    string.Equals(x.Maidata.MaidataDirectoryName, maidata.MaidataDirectoryName,
                        StringComparison.Ordinal));

                if (existingIndex >= 0)
                {
                    MaidataList[existingIndex].Maidata.UnloadResources();
                    MaidataList[existingIndex] = new MaidataReferenceCountPair
                    {
                        Maidata = maidata,
                        Referenced = false
                    };
                }
                else
                {
                    MaidataList.Add(new MaidataReferenceCountPair
                    {
                        Maidata = maidata,
                        Referenced = false
                    });
                }
            }

            try
            {
                UIManager.Instance.UpdateTMPAtlas(Maidata.UsedCharacters.ToArray());
            }
            catch (Exception ex)
            {
                Logger.LogError($"{ex.Message} Stack Trace: {ex.StackTrace}");
            }
        }

        private static bool TryCreateMaidata(string levelPath, out Maidata maidata)
        {
            maidata = null;

            var actualSongOggPath = "";
            if (!(FileExistsIgnoreCase(Path.Combine(levelPath, "maidata.txt"), out var actualMaidataPath) &&
                  (FileExistsIgnoreCase(Path.Combine(levelPath, "track.mp3"), out var actualSongMp3Path) ||
                   FileExistsIgnoreCase(Path.Combine(levelPath, "track.ogg"), out actualSongOggPath))))
                return false;

            var aviExists = FileExistsIgnoreCase(Path.Combine(levelPath, "pv.avi"), out var actualPvPathAvi);
            FileExistsIgnoreCase(Path.Combine(levelPath, "pv.mp4"), out var actualPvPathMp4);

            var pngExists = FileExistsIgnoreCase(Path.Combine(levelPath, "bg.png"), out var actualBgPathPng);
            var jpgExists = FileExistsIgnoreCase(Path.Combine(levelPath, "bg.jpg"), out var actualBgPathJpg);

            if (!jpgExists)
                FileExistsIgnoreCase(Path.Combine(levelPath, "bg.jpeg"), out actualBgPathJpg);

            maidata = new Maidata(actualMaidataPath,
                File.Exists(actualSongMp3Path) ? actualSongMp3Path : actualSongOggPath,
                aviExists ? actualPvPathAvi : actualPvPathMp4,
                pngExists ? actualBgPathPng : actualBgPathJpg);

            return true;
        }

        private static bool FileExistsIgnoreCase(string input, out string actualPath)
        {
            actualPath = "";

            if (string.IsNullOrEmpty(input)) return false;

            try
            {
                var directory = Path.GetDirectoryName(input);
                var fileName = Path.GetFileName(input);

                if (string.IsNullOrEmpty(directory)) directory = Directory.GetCurrentDirectory();

                if (!Directory.Exists(directory)) return false;

                var matches = Directory.GetFiles(directory, fileName, new EnumerationOptions
                {
                    MatchCasing = MatchCasing.CaseInsensitive,
                    RecurseSubdirectories = false
                });

                if (matches.Length > 0)
                {
                    actualPath = matches[0];
                    return true;
                }
            }
            catch (Exception)
            {
                return false;
            }

            return false;
        }

        public struct LoadProgressReport
        {
            public int Current;
            public int Total;
            public string Message;
            public float Percentage => Total > 0 ? (float)Current / Total : 0f;
        }
    }
}