using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.IO;

[Serializable]
public class Language
{
    public string code;
    public string full;
}

[Serializable]
public class Translation
{
    public string lang;
    public string text;
}

[Serializable]
public class LocalizedString
{
    public string text;

    public List<Translation> translations;

    public string GetLocalizedString(Localization.Language lang)
    {
        if (translations.Find(x => x.lang == lang.ToString()) != null)
            return translations.Find(x => x.lang == lang.ToString()).text;
        else
            return translations.Find(x => x.lang == Localization.Language.en.ToString()).text;
    }
    public string GetLocalizedString(string lang)
    {
        if (translations.Find(x => x.lang == lang) != null)
            return translations.Find(x => x.lang == lang).text;
        else
            return translations.Find(x => x.lang == "en").text;
    }
}

[Serializable]
public class LocalizedDictionary
{
    public List<Language> languages;
    public List<LocalizedString> strings;

    public LocalizedDictionary()
    {
        strings = new();
    }
}

public class Localization
{
    public static readonly string sep = "\t";
    public static readonly string ui_path = "ui.tsv";
    public enum Language { en, it, es, fi, bs, bg, sl }
    public List<string> languages;

    public static LocalizedDictionary dict;

    //private static Dictionary<string, Dictionary<string, string>> localizedTexts;
    private static Dictionary<string, string> localizedDictionary;


    public static bool HasLocalizationData()
    {
        return localizedDictionary != null;
    }
    public static void AddLocalizedStrings(Dictionary<string, string> strings)
    {
        if (strings != null)
        {
            localizedDictionary ??= new();

            foreach ((string key, string value) in strings)
            {
                localizedDictionary[key] = value;
            }
        }
        else
        {
            Debug.Log("Loaded localized dictionary was null");
        }
    }
    public static void SetLocalizedStrings(Dictionary<string, string> strings)
    {
        if (strings != null)
        {
            localizedDictionary = new();

            foreach ((string key, string value) in strings)
            {
                localizedDictionary[key] = value;
            }
        }
        else
        {
            Debug.Log("Loaded localized dictionary was null");
        }
    }

    public static Dictionary<string, string> LoadLocalizationData(string tsvData)
    {
        string tsvFile = tsvData;
        //Debug.Log("tsv data: " + tsvFile);
        //localizedTexts = new Dictionary<string, Dictionary<string, string>>();
        Dictionary<string, string>  localizedTexts = new Dictionary<string, string>();
        //string csvFile = File.ReadAllText(Path.Combine(Application.streamingAssetsPath, fileName));
        //yield return LoadingManager.Instance.StartCoroutine(LoadingManager.LoadFileC(fileName));

        if (tsvFile == null)
        {
            Debug.Log($"Data not found! Probably it has not been loaded correctly.");
            return null;
        }

        string[] lines = tsvFile.Split('\n');
        string[] headers = lines[0].Split(sep);

        for (int i = 1; i < lines.Length; i++)
        {
            string[] columns = lines[i].Split(sep);
            if (columns.Length < headers.Length) continue;
            string key = columns[0];
            //if (!localizedTexts.ContainsKey(key))
                //localizedTexts[key] = new Dictionary<string, string>();

            //for (int j = 1; j < headers.Length; j++) // Start from column 2 (languages)
            //{
                //string langCode = headers[1].Trim();
                string translation = columns[1].Trim();

                //localizedTexts[key][langCode] = translation;
                localizedTexts[key] = translation;
            //}
        }
        return localizedTexts;

        //Debug.Log("Localization data loaded successfully!");
    }

    public static string CapGet(string s)
    {
        return Cap(Get(s));
    }
    public static string Cap(string t)
    {
        t = char.ToUpper(t[0]) + t[1..];
        return t;
    }

    public static string Get(string identifier)
    {
        return TabGet(identifier);
    }

    public static string TabGet(string key)
    {
        //if (localizedTexts.ContainsKey(key) && localizedTexts[key].ContainsKey(lang))
        //return localizedTexts[key][lang];
        if (localizedDictionary != null)
        {
            if (localizedDictionary.ContainsKey(key) && localizedDictionary[key] != null)
                return localizedDictionary[key];
        }
        return $"[{key}]";
    }

    public class JsonTranslation
    {

        public static string Get(Localization.Language language, string text)
        {
            LocalizedString ls = dict.strings.Find(x => x.text == text);
            if (ls != null)
                return ls.GetLocalizedString(language);
            return text;
        }

        public static string Get(string language, string text)
        {
            LocalizedString ls = dict.strings.Find(x => x.text == text);
            if (ls != null)
                return ls.GetLocalizedString(language);
            return text;
        }
    }
}
