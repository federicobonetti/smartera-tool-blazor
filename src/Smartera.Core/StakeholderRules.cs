using System;
using System.Collections.Generic;
using System.Linq;

// The SIP's stakeholder types (Unity: StakeholderView, AddStakeholder, StakeholderManager, DeleteStakeholderType).
// Unity stores a type as the label shown in its dropdown, in the language of the moment (GetStakeholderTypes), and
// Unity stays live until M6, so the web stores it the same way. To read it back, a label in any of the 7 languages
// is recognised as its code, so it shows in the current language and counts as the same type.
public static class StakeholderRules
{
    public static IReadOnlyList<string> Codes => StakeholderType.stakeholderTypeCodes;

    // Unity's stakeholder_<code> texts in en, it, es, fi, bg, bs, sl (StreamingAssets/Translations/*_ui.tsv; a test
    // checks they still match).
    public static readonly IReadOnlyDictionary<string, string[]> Labels = new Dictionary<string, string[]>
    {
        ["governmental"] = new[] { "Governmental and administrative public bodies", "Enti pubblici governativi e amministrativi", "Organismos públicos gubernamentales y administrativos", "Valtion ja hallinnon julkiset elimet", "Държавни и административни публични органи", "Vladina i upravna javna tijela", "Vladni in upravni javni organi" },
        ["local"] = new[] { "Local communities, non-governmental organisations (NGOs) and local associations", "Comunità locali, organizzazioni non governative (ONG) e associazioni locali", "Comunidades locales, organizaciones no gubernamentales (ONG) y asociaciones locales", "Paikallisyhteisöt, kansalaisjärjestöt (NGOt) ja paikallisyhdistykset", "Местни общности, неправителствени организации (НПО) и местни сдружения", "Lokalne zajednice, nevladine organizacije (NVO) i lokalna udruženja", "Lokalne skupnosti, nevladne organizacije (NVO) in lokalna društva" },
        ["academic"] = new[] { "Academic and research institutions", "Istituti accademici e di ricerca", "Instituciones académicas y de investigación", "Akateemiset ja tutkimuslaitokset", "Академични и научноизследователски институции", "Akademske i istraživačke institucije", "Akademske in raziskovalne ustanove" },
        ["private"] = new[] { "Private sector and entrepreneurs", "Settore privato e imprenditori", "Sector privado y emprendedores", "Yksityinen sektori ja yrittäjät", "Частен сектор и предприемачи", "Privatni sektor i poduzetnici", "Zasebni sektor in podjetniki" },
        ["innovation"] = new[] { "Innovation brokers and facilitators", "Intermediari e facilitatori dell'innovazione", "Agentes y facilitadores de innovación", "Innovaatiovälittäjät ja -fasilitaattorit", "Иновационни брокери и фасилитатори", "Inovacioni posrednici i fasilitatori", "Posredniki in spodbujevalci inovacij" },
        ["experts"] = new[] { "Experts and professionals", "Esperti e professionisti", "Expertos y profesionales", "Asiantuntijat ja ammattilaiset", "Експерти и специалисти", "Stručnjaci i profesionalci", "Strokovnjaki in profesionalci" },
    };

    // Rights, as Unity's Inspector values: add (Creation) co-designer or above; delete (Deletion) owner or above.
    public static bool CanAdd(SIP sip) => Allowed(sip, ActionMode.Creation);
    public static bool CanDelete(SIP sip) => Allowed(sip, ActionMode.Deletion);

    private static bool Allowed(SIP sip, ActionMode action)
    {
        User user = sip?.GetCurrentAccountInSIP();
        return user != null && PrivilegeManager.PrivilegeMatch(action, user);
    }

    // The code of a stored type: a code itself, or a label in any language; null when unknown.
    public static string CodeOf(string type)
    {
        if (string.IsNullOrWhiteSpace(type)) return null;
        string t = type.Trim();
        foreach (var entry in Labels)
            if (string.Equals(entry.Key, t, StringComparison.OrdinalIgnoreCase)
                || entry.Value.Any(label => string.Equals(label, t, StringComparison.OrdinalIgnoreCase)))
                return entry.Key;
        return null;
    }

    // What to show: the current language's label of a known type; anything else as stored, as Unity shows it.
    public static string Label(string type)
    {
        string code = CodeOf(type);
        return code == null ? type ?? "" : StakeholderType.GetTranslatedTypeFromCode(code);
    }

    public static bool Same(string a, string b)
    {
        string ca = CodeOf(a), cb = CodeOf(b);
        return ca != null ? ca == cb : string.Equals(a?.Trim(), b?.Trim(), StringComparison.Ordinal);
    }

    public static bool Has(SIP sip, string code) => sip?.stakeholderTypes?.Any(s => s != null && Same(s.type, code)) == true;

    // Unity: AddStakeholder.Action + StakeholderManager.AddToSIP: the dropdown's label (current language) and the
    // text. A type the SIP already has, in any language, is not added again. True when added.
    public static bool Add(SIP sip, string code, string description)
    {
        if (sip == null || !Codes.Contains(code) || Has(sip, code)) return false;
        sip.AddStakeholderType(new StakeholderType(StakeholderType.GetTranslatedTypeFromCode(code), description ?? ""));
        return true;
    }

    // Unity: DeleteStakeholderType (SIP.RemoveStakeholderType). By value, from the SIP and from its sessions: Unity
    // compares references, which after a reload no longer removes the sessions' copies.
    public static void Delete(SIP sip, StakeholderType type)
    {
        if (sip == null || type == null) return;
        sip.stakeholderTypes?.RemoveAll(s => s == type || (s != null && Same(s.type, type.type) && s.description == type.description));
        foreach (Session session in sip.GetSessions())
            session?.stakeholderTypes?.RemoveAll(s => s != null && Same(s.type, type.type));
    }
}
