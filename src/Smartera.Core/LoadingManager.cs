using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using Newtonsoft.Json;
using UnityEngine;

// Extracted from Unity's LoadingManager: parsing and per-SIP mission/badge setup only.
public static class LoadingManager
{
    public static List<Card> cards;
    public static List<Mission> missions;
    public static List<Badge> badges;

    // Unity: LoadingManager.LoadIngredients. SIPs saved before the "sustainability" ingredient existed get it, active,
    // when they open (in memory; it is saved with the next change). True when it was added.
    public static bool AddMissingSustainability(SIP sip)
    {
        if (sip == null) return false;
        sip.ingredients ??= new List<Ingredient>();
        if (sip.ingredients.Exists(x => x?.name != null && x.name.Contains("sustainability"))) return false;
        sip.AddIngredient(new Ingredient("sustainability"));
        return true;
    }

    public static string CleanString(string input)
    {
        return input.Replace("\r", "").Replace("\n", "");
    }

    public static string GetIngredientDescription(string ingName)
    {
        if (string.IsNullOrEmpty(ingName))
            return string.Empty;
        string key = IngredientDescriptionKey(ingName);
        string description = Localization.Get(key);
        if (string.IsNullOrWhiteSpace(description) || description == $"[{key}]")
            return BuildIngredientDescription(cards, ingName);
        return description;
    }

    public static string IngredientDescriptionKey(string ingName)
    {
        return "ingdesc_" + Ingredient.GetCode(ingName);
    }

    public static string BuildIngredientDescription(List<Card> cardList, string ingName)
    {
        if (cardList == null || string.IsNullOrEmpty(ingName))
            return string.Empty;
        string code = Ingredient.GetCode(ingName);
        IEnumerable<string> titles = cardList
            .Where(c => c != null && !string.IsNullOrWhiteSpace(c.title) && !string.IsNullOrEmpty(c.ingredient)
                        && Ingredient.GetCode(c.ingredient) == code)
            .Select(c => "• " + c.title.Trim());
        return string.Join("\n", titles);
    }

    public static List<Mission> ParseMissionsTSV(string tsv)
    {
        string[] lines = tsv.Split('\n');
        List<Mission> missions = new List<Mission>();
        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(line))
                continue;

            string[] fields = line.Split('\t');
            if (fields.Length < 8)
            {
                Debug.LogWarning($"Invalid TSV line {i + 1}: '{line}'");
                continue;
            }
            if (!int.TryParse(fields[5], out int completionThreshold) ||
                !int.TryParse(fields[7], out int activationThreshold))
            {
                Debug.LogWarning($"Invalid TSV line {i + 1}: non-numeric thresholds.");
                continue;
            }
            var mission = new Mission()
            {
                identifier = fields[0],
                title = fields[1],
                description = fields[2],
                completionMode = fields[3].Trim(),
                completionType = fields[4].Trim(),
                completionThreshold = completionThreshold,
                activationType = fields[6].Trim(),
                activationThreshold = activationThreshold
            };
            missions.Add(mission);
        }

        return missions;
    }

    public static List<Badge> ParseBadgesTSV(string tsv)
    {
        string[] lines = tsv.Split('\n');
        List<Badge> badges = new List<Badge>();
        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(line))
                continue;

            string[] fields = line.Split('\t');
            if (fields.Length < 9)
            {
                Debug.LogWarning($"Invalid TSV line {i + 1}: '{line}'");
                continue;
            }
            if (!int.TryParse(fields[5], out int completionThreshold) ||
                !int.TryParse(fields[7], out int activationThreshold))
            {
                Debug.LogWarning($"Invalid TSV line {i + 1}: non-numeric thresholds.");
                continue;
            }
            var badge = new Badge()
            {
                identifier = fields[0],
                name = fields[1],
                description = fields[2],
                completionMode = fields[3].Trim(),
                completionType = fields[4].Trim(),
                completionThreshold = completionThreshold,
                activationType = fields[6].Trim(),
                activationThreshold = activationThreshold,
                imageKey = fields[8].Trim()
            };
            badges.Add(badge);
        }

        return badges;
    }

    public static List<Card> ParseIngredientCardTSV(string tsv)
    {
        // Rows end with "\n" or "\r\n"; a bare "\r" is an in-cell line break (Excel on Mac) and must not split a row.
        string[] lines = tsv.Split('\n').Select(line => line.TrimEnd('\r')).ToArray();
        if (lines.Length < 3) return new List<Card>();

        List<Card> allCards = new List<Card>();
        string[] headerFields = lines[0].Split('\t');

        // Each category is a block of 3 columns; read every block in the header (no fixed category count).
        for (int col = 0; col + 2 < headerFields.Length; col += 3)
        {
            string ingredientName = headerFields[col];
            if (string.IsNullOrWhiteSpace(ingredientName)) continue;
            Card currentCard = null;
            int lastId = -1;

            for (int i = 2; i < lines.Length; i++)
            {
                string[] fields = lines[i].Split('\t');
                if (fields.Length <= col + 2 || string.IsNullOrEmpty(fields[col])) continue;

                // Estrazione ID (formato previsto: prefisso-prefisso-ID)
                string[] idParts = fields[col].Split('-');
                if (idParts.Length < 3 || !int.TryParse(idParts[2], out int newId)) continue;

                // Se l'ID cambia, salviamo la carta precedente e ne creiamo una nuova
                if (newId != lastId)
                {
                    if (currentCard != null) allCards.Add(currentCard);

                    currentCard = new Card
                    {
                        ingredient = ingredientName,
                        identifier = newId.ToString(),
                        title = fields[col + 2] // Titolo di default dalla prima riga della carta
                    };
                    lastId = newId;
                }

                string key = fields[col + 1].ToLower();
                string value = CleanString(fields[col + 2]);

                // Gestione dati con Switch semplificato
                switch (key)
                {
                    case "title": currentCard.title = value; break;
                    case "description": currentCard.description = value; break;
                    case "question": currentCard.question = value; break;

                    // Raggruppiamo i casi simili usando StartsWith o pattern matching
                    case string s when s.StartsWith("subtitle"):
                        currentCard.paragraphs.Add(new Paragraph(value));
                        break;
                    case string s when s.StartsWith("subtext"):
                        if (currentCard.paragraphs.Count > 0)
                            currentCard.paragraphs.Last().text = value;
                        break;
                }
            }
            // Aggiungiamo l'ultima carta processata per questa categoria
            if (currentCard != null) allCards.Add(currentCard);
        }

        return allCards;
    }

    public static void CheckMissions()
    {
        if (SaveManager.currentSession?.SIPs == null) return;
        foreach (SIP sip in SaveManager.currentSession.SIPs)
        {
            if (LoadingManager.missions != null && LoadingManager.missions.Count > 0)
            {
                sip.activeMissions ??= new();
                foreach (Mission mission in LoadingManager.missions)
                {
                    Mission activeMission = sip.activeMissions.Find(m => m.identifier == mission.identifier);
                    if (activeMission == null) //if mission is not present
                    {
                        Mission sipMission = mission.Clone();
                        sipMission.NormalizeLegacy();
                        sip.activeMissions.Add(sipMission);
                        Debug.Log("Mission added to session:" + mission.description);
                    }
                    else
                    {
                        activeMission.NormalizeLegacy();
                        activeMission.UpdateLanguage(mission.title, mission.description);
                    }
                }
            }
            else
                Debug.Log("No missions found");
            FeedbackManager.UpdateCountedMissions(sip, false);
        }
    }

    public static void CheckBadges()
    {
        if (SaveManager.currentSession?.SIPs == null) return;
        foreach (SIP sip in SaveManager.currentSession.SIPs)
        {
            if (LoadingManager.badges != null && LoadingManager.badges.Count > 0)
            {
                sip.activeBadges ??= new();
                foreach (Badge badge in LoadingManager.badges)
                {
                    Badge activeBadge = sip.activeBadges.Find(b => b.identifier == badge.identifier);
                    if (activeBadge == null)
                    {
                        Badge newBadge = new Badge(badge);
                        newBadge.ApplyDefaults();
                        sip.activeBadges.Add(newBadge);
                        ApplyBadgeProgress(sip, newBadge);
                        Debug.Log("Badge added to session:" + newBadge.description);
                    }
                    else
                    {
                        activeBadge.ApplyDefaults();
                        activeBadge.UpdateLanguage(badge.name, badge.description);
                        activeBadge.imageKey = badge.imageKey;
                        activeBadge.completionType = badge.completionType;
                        activeBadge.completionMode = badge.completionMode;
                        activeBadge.activationType = badge.activationType;
                        activeBadge.activationThreshold = badge.activationThreshold;
                        activeBadge.completionThreshold = badge.completionThreshold;
                        ApplyBadgeProgress(sip, activeBadge);
                    }
                }
            }
            else
                Debug.Log("No badges found");
        }
    }

    private static void ApplyBadgeProgress(SIP sip, Badge badge)
    {
        badge.currentValue = FeedbackManager.GetCountedProgress(sip, badge) ?? badge.currentValue;
        if (badge.currentValue >= badge.completionThreshold)
            badge.completed = true;
    }
}
