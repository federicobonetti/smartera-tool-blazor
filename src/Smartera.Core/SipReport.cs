using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

public enum SipReportField { Title, Description, Challenges, Country, Region, Place, Population }

public enum SipReportDimension { Enabling, Mobility, Government, Economy, Environment, Services }

// The SIP report (Unity: TemplateView + ConvertToMarkup, whose order came from the scene): its fields, what it
// lists and the printed page. Works on SaveManager.currentSIP, like the page header written by HTMLFile.
public sealed class SipReport
{
    // Stands in the page for the board picture; see HTMLFile.EmbedImage.
    public const string ImageIdentifier = "HIVE_IMAGE_URL";
    private const string DefaultIngredientColor = "6C6C6C"; // IngredientCategory.prefab

    public static readonly IReadOnlyList<SipReportField> MainFields =
        new[] { SipReportField.Title, SipReportField.Description, SipReportField.Challenges };
    public static readonly IReadOnlyList<SipReportField> ContextFields =
        new[] { SipReportField.Country, SipReportField.Region, SipReportField.Place, SipReportField.Population };
    public static readonly IReadOnlyList<SipReportDimension> Dimensions =
        (SipReportDimension[])Enum.GetValues(typeof(SipReportDimension));

    private readonly SIP sip;

    public SipReport()
    {
        sip = SaveManager.currentSIP ?? throw new InvalidOperationException("No SIP is open.");
        sip.template ??= new Template();
    }

    public static string LabelKey(SipReportField field) => field switch
    {
        SipReportField.Title => "title",
        SipReportField.Description => "description",
        SipReportField.Challenges => "challenges_addressed",
        SipReportField.Country => "country",
        SipReportField.Region => "region",
        SipReportField.Place => "place",
        _ => "population_affected",
    };

    public static string LabelKey(SipReportDimension dimension) => dimension switch
    {
        SipReportDimension.Enabling => "d_enabling_factors",
        SipReportDimension.Mobility => "d_mobility_transport",
        SipReportDimension.Government => "d_smart_governance",
        SipReportDimension.Economy => "d_economy_factor",
        SipReportDimension.Environment => "d_environmental_climate",
        _ => "d_services_general",
    };

    // Co-designers and above edit the report; everyone can read and print it.
    public bool CanEdit =>
        sip.GetCurrentAccountInSIP() is User user && PrivilegeManager.PrivilegeMatch(ActionMode.Interaction, user);

    public string Get(SipReportField field)
    {
        string text = WithoutCaretMark(Stored(field));
        // The report keeps its own title; the SIP title is only the default.
        return field == SipReportField.Title && text == "" ? sip.GetTitle() ?? "" : text;
    }

    // REPORT-6: older Unity versions saved U+200B, which their input fields use for the caret.
    private static string WithoutCaretMark(string text) => (text ?? "").Replace("\u200B", "");

    private string Stored(SipReportField field) => field switch
    {
        SipReportField.Title => sip.template.title,
        SipReportField.Description => sip.template.description,
        SipReportField.Challenges => sip.template.challengesAddressed,
        SipReportField.Country => sip.template.country,
        SipReportField.Region => sip.template.region,
        SipReportField.Place => sip.template.place,
        _ => sip.template.populationAffected,
    };

    // Saves at once, like Unity when a field loses the focus.
    public void Set(SipReportField field, string text)
    {
        if (!CanEdit) return;
        switch (field)
        {
            case SipReportField.Title: sip.template.SetTitle(text); break;
            case SipReportField.Description: sip.template.SetDescription(text); break;
            case SipReportField.Challenges: sip.template.SetChallenges(text); break;
            case SipReportField.Country: sip.template.SetCountry(text); break;
            case SipReportField.Region: sip.template.SetRegion(text); break;
            case SipReportField.Place: sip.template.SetPlace(text); break;
            default: sip.template.SetPopulation(text); break;
        }
        SaveManager.Save();
    }

    public bool IsChecked(SipReportDimension dimension) => dimension switch
    {
        SipReportDimension.Enabling => sip.template.enabling,
        SipReportDimension.Mobility => sip.template.mobility,
        SipReportDimension.Government => sip.template.government,
        SipReportDimension.Economy => sip.template.economy,
        SipReportDimension.Environment => sip.template.environment,
        _ => sip.template.services,
    };

    public void SetChecked(SipReportDimension dimension, bool value)
    {
        if (!CanEdit) return;
        switch (dimension)
        {
            case SipReportDimension.Enabling: sip.template.enabling = value; break;
            case SipReportDimension.Mobility: sip.template.mobility = value; break;
            case SipReportDimension.Government: sip.template.government = value; break;
            case SipReportDimension.Economy: sip.template.economy = value; break;
            case SipReportDimension.Environment: sip.template.environment = value; break;
            default: sip.template.services = value; break;
        }
        SaveManager.Save();
    }

    // Active ingredients that have instances, in the SIP's order.
    public List<Ingredient> GetIngredients() =>
        sip.GetIngredients().Where(i => i.active && i.instances.Count > 0).ToList();

    public static string ColorOf(Ingredient ingredient) => IngredientColors.HexOf(ingredient.name, DefaultIngredientColor);

    public string FileName => HTMLFile.GetReportFileName(sip.GetTitle());

    // The page to print. Without a picture the rest of the report is still complete.
    public string BuildHtml(bool withImage = true)
    {
        var file = new HTMLFile();
        file.AddHeader(Localization.CapGet("sip_report"), 1);
        file.AddSeparator();
        AddFields(file, MainFields);

        AddSection(file, "dimensions");
        foreach (SipReportDimension dimension in Dimensions.Where(IsChecked))
            file.AddParagraph(Localization.CapGet(LabelKey(dimension)), null);

        AddSection(file, "context");
        AddFields(file, ContextFields);

        AddSection(file, "ingredients");
        if (withImage)
            file.AddImage(ImageIdentifier);
        foreach (Ingredient ingredient in GetIngredients())
        {
            file.OpenGroup(Ingredient.GetTranslationFromFullName(ingredient.name), ToColor(ColorOf(ingredient)));
            foreach (Instance instance in ingredient.instances)
                file.AddParagraph(instance.name, instance.description);
            file.CloseGroup();
        }

        AddSection(file, "stakeholders");
        AddChips(file, sip.GetStakeholderTypes());

        AddSection(file, "sessions");
        foreach (Session session in sip.GetSessions())
        {
            file.OpenParagraphBox(session.title, session.description);
            AddChips(file, session.stakeholderTypes);
            file.CloseBox();
        }

        file.FinalizeFile();
        return file.FileContent;
    }

    private static void AddSection(HTMLFile file, string key) => file.AddHeader(Localization.CapGet(key), 2);

    // Blank fields are left out of the page.
    private void AddFields(HTMLFile file, IEnumerable<SipReportField> fields)
    {
        foreach (SipReportField field in fields)
        {
            string text = Get(field);
            if (!string.IsNullOrWhiteSpace(text))
                file.AddParagraph(Localization.CapGet(LabelKey(field)), text);
        }
    }

    private static void AddChips(HTMLFile file, List<StakeholderType> stakeholders)
    {
        foreach (StakeholderType stakeholder in stakeholders)
            file.AddChip(stakeholder.type);
    }

    private static Color ToColor(string hex)
    {
        int rgb = int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
