using System.Collections.Generic;

// SESAM-D4: emotion entries saved before dimensionCode existed store the dimension as the
// localized name shown in the dropdown. These are all the names the 7 questionnaires have
// used, mapped to their dimension code, so old entries can be shown in any language.
public static class DimensionLegacyNames
{
    static readonly Dictionary<string, string> NameToCode = new Dictionary<string, string>
    {
        // en
        { "Enabling Factors", "enabling_factors" },
        { "Mobility", "mobility_transport" },
        { "Economy", "economy_factor" },
        { "Governance and Policies", "smart_governance" },
        { "Services of general interest", "services_general" },
        { "Environment and climate-related SDGs", "environmental_climate" },
        // it
        { "Fattori abilitanti", "enabling_factors" },
        { "Mobilità", "mobility_transport" },
        { "Economia", "economy_factor" },
        { "Governance e politiche", "smart_governance" },
        { "Servizi di interesse generale", "services_general" },
        { "Ambiente e obiettivi di sviluppo sostenibile (SDG) legati al clima", "environmental_climate" },
        // es
        { "Factores habilitadores", "enabling_factors" },
        { "Movilidad", "mobility_transport" },
        { "Economía", "economy_factor" },
        { "Gobernanza y políticas", "smart_governance" },
        { "Servicios de interés general", "services_general" },
        { "Medio ambiente y ODS relacionados con el clima", "environmental_climate" },
        // bg
        { "Разрешаващи фактори", "enabling_factors" },
        { "Мобилност", "mobility_transport" },
        { "Икономика", "economy_factor" },
        { "Управление и политики", "smart_governance" },
        { "Услуги от общ интерес", "services_general" },
        { "Околна среда и цел за устойчиво развитие (ЦУР), свързани с климата", "environmental_climate" },
        // bs (sl shares "Mobilnost")
        { "Faktori omogućavanja", "enabling_factors" },
        { "Mobilnost", "mobility_transport" },
        { "Ekonomija", "economy_factor" },
        { "Upravljanje i politike", "smart_governance" },
        { "Usluge od opšteg interesa", "services_general" },
        { "Okoliš i ciljevi održivog razvoja (SDG) povezani s klimom", "environmental_climate" },
        // sl
        { "Omogočitveni dejavniki", "enabling_factors" },
        { "Gospodarstvo", "economy_factor" },
        { "Upravljanje in politike", "smart_governance" },
        { "Storitve splošnega pomena", "services_general" },
        { "Okolje in podnebni cilji trajnostnega razvoja (SDG)", "environmental_climate" },
        // fi
        { "Mahdollistavat tekijät", "enabling_factors" },
        { "Liikkuvuus", "mobility_transport" },
        { "Talous", "economy_factor" },
        { "Hallinto ja politiikka", "smart_governance" },
        { "Yleishyödylliset palvelut", "services_general" },
        { "Ympäristö ja ilmastoon liittyvät kestävän kehityksen tavoitteet (SDG)", "environmental_climate" },
    };

    // Returns the dimension code for a saved name, or null when the name is unknown.
    public static string GetCode(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return null;
        return NameToCode.TryGetValue(name.Trim(), out string code) ? code : null;
    }
}
