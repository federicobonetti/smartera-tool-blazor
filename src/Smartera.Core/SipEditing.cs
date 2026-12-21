using Newtonsoft.Json.Linq;

// Creating, editing and deleting a SIP from the SIPs page (Unity: InputSIPBehaviour, EditSIP, SIPCardLogic).
public static class SipEditing
{
    // The bundled pictures (Unity: Resources/Pictures; the web copies them to unity/pictures/<name>.jpg).
    // SipEditingTests checks this list against Unity's folder.
    public static readonly string[] Pictures =
    {
        "pexels-500photos-com-15338-93398_processed_by_imagy",
        "pexels-alena-koval-233944-886521_processed_by_imagy",
        "pexels-anastasia-shuraeva-6232531_processed_by_imagy",
        "pexels-bianka-becsi-2148506831-33657675_processed_by_imagy",
        "pexels-burst-374103_processed_by_imagy",
        "pexels-chokniti-khongchum-1197604-3938023_processed_by_imagy",
        "pexels-cottonbro-5081930_processed_by_imagy",
        "pexels-cottonbro-8090125_processed_by_imagy",
        "pexels-cytonn-955389_processed_by_imagy",
        "pexels-darshan394-1044329_processed_by_imagy",
        "pexels-davidmcbee-392031_processed_by_imagy",
        "pexels-dom-j-7304-45717_processed_by_imagy",
        "pexels-dreamypixel-552779_processed_by_imagy",
        "pexels-ekaterina-bolovtsova-6077447_processed_by_imagy",
        "pexels-ella-olsson-572949-3026802_processed_by_imagy",
        "pexels-energepic-com-27411-110469_processed_by_imagy",
        "pexels-fauxels-3183150_processed_by_imagy",
        "pexels-fauxels-3183153_processed_by_imagy",
        "pexels-fauxels-3184291_processed_by_imagy",
        "pexels-field-engineer-147254-442150_processed_by_imagy",
        "pexels-fotios-photos-735182_processed_by_imagy",
        "pexels-gabrielacheloni-2191432_processed_by_imagy",
        "pexels-garrison-gao-56316964-7883882_processed_by_imagy",
        "pexels-goumbik-669619_processed_by_imagy",
        "pexels-grizzlybear-1297307_processed_by_imagy",
        "pexels-hikaique-97899_processed_by_imagy",
        "pexels-ivan-s-9629684_processed_by_imagy",
        "pexels-ivo-rainha-527110-1290141_processed_by_imagy",
        "pexels-jakeheinemann-1482101_processed_by_imagy",
        "pexels-jeshoots-com-147458-442587_processed_by_imagy",
        "pexels-jonathanborba-3076509_processed_by_imagy",
        "pexels-jplenio-1118865_processed_by_imagy",
        "pexels-kateryna-babaieva-1423213-2760241_processed_by_imagy",
        "pexels-kevinmenajang-982657_processed_by_imagy",
        "pexels-kobeboy-1516440_processed_by_imagy",
        "pexels-leah-newhouse-50725-185933_processed_by_imagy",
        "pexels-lukas-hartmann-304281-1276235_processed_by_imagy",
        "pexels-mali-802221_processed_by_imagy",
        "pexels-marcin-jozwiak-199600-3634730_processed_by_imagy",
        "pexels-marco-pozzi-2156102230-34038187_processed_by_imagy",
        "pexels-mzynasx-18625953_processed_by_imagy",
        "pexels-pixabay-161097_processed_by_imagy",
        "pexels-pixabay-163064_processed_by_imagy",
        "pexels-pixabay-163100_processed_by_imagy",
        "pexels-pixabay-210095_processed_by_imagy",
        "pexels-pixabay-265216_processed_by_imagy",
        "pexels-pixabay-356040_processed_by_imagy",
        "pexels-pixabay-38271_processed_by_imagy",
        "pexels-pixabay-415071_processed_by_imagy",
        "pexels-pixabay-462042_processed_by_imagy",
        "pexels-quang-nguyen-vinh-222549-2166456_processed_by_imagy",
        "pexels-shashank-893975_processed_by_imagy",
        "pexels-suntorn-somtong-386224-1029243_processed_by_imagy",
        "pexels-tara-winstead-8386440_processed_by_imagy",
        "pexels-thirdman-5048613_processed_by_imagy",
        "pexels-tomfisk-1595104_processed_by_imagy",
        "pexels-tomfisk-3181031_processed_by_imagy",
        "pexels-trinitykubassek-288621_processed_by_imagy",
        "pexels-veerasak-piyawatanakul-392493-1170184_processed_by_imagy",
        "pexels-vividcafe-681335_processed_by_imagy",
        "pexels-yigithan02-1108528_processed_by_imagy",
        "pexels-yury-kim-181374-585418_processed_by_imagy"
    };

    // Unity: InputSIPBehaviour.Add. The creator becomes owner; the SIP gets the default ingredients, phases and a code.
    // picture: a bundled picture's name (Resources/Pictures, without extension), or null for none.
    public static SIP Create(Save save, string title, string description, string picture)
    {
        var sip = new SIP(save.currentAccount);
        sip.SetTitle(title);
        sip.SetDescription(description);
        sip.SetCreationDate();
        if (!string.IsNullOrEmpty(picture)) sip.picturePath = picture;
        save.AddSIP(sip);
        return sip;
    }

    // Unity: InputSIPBehaviour.Edit. A null picture keeps the current one, as in Unity.
    public static void Edit(SIP sip, string title, string description, string picture)
    {
        sip.SetTitle(title);
        sip.SetDescription(description);
        if (!string.IsNullOrEmpty(picture)) sip.picturePath = picture;
    }

    // Unity: EditSIP.Effect. The caller also deletes it on the server (DELETE sip/{id}) and saves.
    // FIX-21: matched by id, and taken out of the published list too, so deleting a published SIP from its card
    // removes the card and cannot leave a copy that a later save would send back to the server.
    public static void Delete(Save save, SIP sip)
    {
        if (sip == null) return;
        if (SaveManager.currentSIP != null && SaveManager.currentSIP.id == sip.id) SaveManager.currentSIP = null;
        save.SIPs?.RemoveAll(s => s != null && s.id == sip.id);
        save.publishedSIPs?.RemoveAll(s => s != null && s.id == sip.id);
    }

    // FIX-21: the server returns a published SIP of the user's both in "my SIPs" and in "published". The published
    // list then uses the same object as "my SIPs", so an edit or a publish made on either card changes the SIP the
    // app saves.
    public static void ShareCopies(Save save)
    {
        if (save.SIPs == null || save.publishedSIPs == null) return;
        for (int i = 0; i < save.publishedSIPs.Count; i++)
        {
            SIP published = save.publishedSIPs[i];
            SIP mine = published == null ? null : save.SIPs.Find(s => s != null && s.id == published.id);
            if (mine != null) save.publishedSIPs[i] = mine;
        }
    }

    // Unity: the Edit and Delete menu items need Deletion (owner and above), checked on the card's SIP.
    public static bool CanEditOrDelete(SIP sip)
    {
        User user = sip?.GetCurrentAccountInSIP();
        return user != null && PrivilegeManager.PrivilegeMatch(ActionMode.Deletion, user);
    }

    // Unity: SIPCardLogic.UpdateLikeCount. The server answers with the list of likes; the count is its length.
    // Null when the answer is empty or not a list: the card keeps its number.
    public static int? LikeCount(string response)
    {
        if (string.IsNullOrEmpty(response)) return null;
        try { return JToken.Parse(response) is JArray likes ? likes.Count : (int?)null; }
        catch (Newtonsoft.Json.JsonReaderException) { return null; }
    }
}
