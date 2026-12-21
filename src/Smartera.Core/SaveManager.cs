using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using Newtonsoft.Json;
using UnityEngine;

// Extracted from Unity's SaveManager. Saving itself is done by the app through SaveRequested.
public static class SaveManager
{
    public static Save currentSession;
    public static SIP currentSIP;
    public static event Action SaveRequested;
    // The SIP to save is fixed when the save is asked for, not when the app gets round to sending it (FIX-21).
    public static event Action<SIP> SipSaveRequested;

    public static void Save() => SaveSIP(currentSIP);

    // Unity: SaveManager.SaveSIP. Saves the preferences and the given SIP (none when it is null).
    public static void SaveSIP(SIP sip)
    {
        SipSaveRequested?.Invoke(sip);
        SaveRequested?.Invoke();
    }

    public static T FromJson<T>(string json)
    {
        return FromJsonNewt<T>(json);
    }

    private static T FromJsonNewt<T>(string json)
    {
        return JsonConvert.DeserializeObject<T>(json);
    }

    public static string ToJson(object obj)
    {
        return ToJsonNewt(obj);
    }

    private static string ToJsonNewt(object json)
    {
        var settings = new JsonSerializerSettings
        {
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
        };
        return JsonConvert.SerializeObject(json, settings);
    }

    public static Localization.Language GetLanguage()
    {
        if (currentSession?.userPreferences != null &&
            Enum.TryParse(currentSession.userPreferences.language, out Localization.Language language))
            return language;
        return Localization.Language.en;
    }

    public static string InvariantDateNow()
    {
        return DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    }

    public static DateTime InvariantParse(string date)
    {
        return DateTime.ParseExact(date, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    }

    // SESSION-1: old saves hold day-first dates ("28/05/2025 10:00:00") or US ones with AM/PM.
    public static bool TryParseDate(string date, out DateTime result)
    {
        string[] formats = { "yyyy-MM-dd HH:mm:ss", "d/M/yyyy H:mm:ss" };
        return DateTime.TryParseExact(date, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out result)
            || DateTime.TryParse(date, CultureInfo.InvariantCulture, DateTimeStyles.None, out result);
    }

    // SESSION-1: the time between two saved dates; zero when one of them cannot be read.
    public static string DurationBetween(string start, string end)
    {
        return TryParseDate(start, out DateTime from) && TryParseDate(end, out DateTime to)
            ? (to - from).ToString()
            : TimeSpan.Zero.ToString();
    }

    public static TimeSpan InvariantSpanParse(string span)
    {
        return TimeSpan.Parse(span, CultureInfo.InvariantCulture);
    }

    public static DateTime Now()
    {
        return DateTime.Parse(InvariantDateNow(), CultureInfo.InvariantCulture);
    }

    public static void UpdateSIPIngredientNamesWithCodes()
    {

        foreach (Ingredient ing in currentSIP.GetIngredients())
        {
            if (Ingredient.ingcodes.ContainsKey(ing.name.ToLower())) //if ing.name is a non-coded name
            {
                ing.name = Ingredient.ingcodes[ing.name.ToLower()]; //ing.name becomes a code
            }
        }
        foreach (Instance inst in currentSIP.GetAllInstances())
        {
            if (Ingredient.ingcodes.ContainsKey(inst.ingredientCategory.ToLower())) //repeat for instances
            {
                inst.ingredientCategory = Ingredient.ingcodes[inst.ingredientCategory.ToLower()];
            }
        }
            
        //SaveManager.Save();
    }
}
