using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

[Serializable]
public class SESAM
{
    public Dictionary<string, int> pairwiseScores = new();
    public Dictionary<string, int> answers = new();
    public Dictionary<string, string> notes = new();
    public Dictionary<string, int> metricRatings = new();
    public List<EmotionMapEntry> emotionEntries = new();

    public Dictionary<string, Dictionary<string, float>> allDimensionWeights = new();
}

[Serializable]
public class DatableEntity
{
    public string creationDate;
}

[Serializable]
public class Account  //Different from User. Account is associated to a session rather than to a person.
{
    public string email;
    public string username;
    public AccountType accountType;
    public Account() { }
    public Account(string username)
    {
        this.username = username;
    }
}
[Serializable]
public class StakeholderType : DatableEntity
{
    public static List<string> stakeholderTypeCodes = new List<string>() {
        "governmental",
        "local",
        "academic",
        "private",
        "innovation",
        "experts" };
    public string type;
    public string description;

    public StakeholderType() { this.creationDate = SaveManager.InvariantDateNow(); }
    public StakeholderType(string type, string description) { this.type = type; this.description = description; this.creationDate = SaveManager.InvariantDateNow(); }
    public static string GetTranslatedTypeFromCode(string code)
    {
        return Localization.CapGet("stakeholder_" + code);
    }
}
//[Serializable]
//public class Stakeholder
//{
//    public string type;

//    public Stakeholder() { }
//    public Stakeholder(string type) { this.type = type; }
//}

[Serializable]

public class Template
{
    public string title;
    public string description;
    public string challengesAddressed;
    public string country;
    public string region;
    public string place;
    public string populationAffected;
    public bool enabling;
    public bool mobility;
    public bool government;
    public bool economy;
    public bool environment;
    public bool services;

    public void SetTitle(string s)
    {
        title = s;
    }
    public void SetDescription(string s)
    {
        description = s;
    }
    public void SetChallenges(string s)
    {
        challengesAddressed = s;
    }
    public void SetCountry(string s)
    {
        country = s;
    }
    public void SetRegion(string s)
    {
        region = s;
    }
    public void SetPlace(string s)
    {
        place = s;
    }
    public void SetPopulation(string s)
    {
        populationAffected = s;
    }
    public void SetEnabling(bool b)
    {
        enabling = b;
    }
    public void SetMobility(bool b)
    {
        mobility = b;
    }
    public void SetGovernment(bool b)
    {
        government = b;
    }
}

public enum ElementType { SIP, Tutorial, Ingredient, Instance, Session, Mission, Stakeholder, IngredientCard, ReflectionCard, Codesigner, OtherSIP, Report, Basic, SESAM }

/*
 * ---Admin users
 * (0) - Admins -> (4)
 * (5) - SIP Managers -> (9)
 * 
 * ---SIP superusers
 * (10) - SIP Owner
 * (11) - Lead codesigners -> (19)
 * (20) - Codesigner
 * (21) - Participants -> (29)
 * 
 * ---SIP users
 * (30) - Guest -> (99)
 * 
 * ---Public
 * (100) - Viewer
 */
public enum ActionMode
{
    [PrivilegeAttribute(100)] //Admin -> Manager -> Owner -> Lead Co -> Co -> Part -> Guest -> Viewer
    View,
    [PrivilegeAttribute(20)] //Admin -> Manager -> Owner -> Lead Co -> Co /
    Interaction,
    [PrivilegeAttribute(20)] //Admin -> Manager -> Owner -> Lead Co -> Co /
    Creation,
    [PrivilegeAttribute(10)] //Admin -> Manager -> Owner /
    Deletion,
    [PrivilegeAttribute(100)] //Admin -> Manager -> Owner -> Lead CO -> CO -> Part -> Guest -> Viewer
    SectionNavigation,
    [PrivilegeAttribute(10)] //Admin -> Manager -> Owner /
    Disclosure
}
[Serializable]
public class Badge : DatableEntity
{
    public string identifier;
    public string name;
    public string description;
    public string imageKey;
    public string completionType;
    public string completionMode;
    public string activationType;
    public int activationThreshold;
    public int completionThreshold;
    public int currentValue;
    public bool completed;

    public Badge() { }
    public Badge(Badge source)
    {
        identifier = source.identifier;
        name = source.name;
        description = source.description;
        imageKey = source.imageKey;
        completionType = source.completionType;
        completionMode = source.completionMode;
        activationType = source.activationType;
        activationThreshold = source.activationThreshold;
        completionThreshold = source.completionThreshold;
    }

    public void SetComplete(bool v)
    {
        this.completed = v;
    }
    public bool IsComplete()
    {
        return completed;
    }
    public void UpdateLanguage(string name, string description)
    {
        this.name = name;
        this.description = description;
    }
    public void ApplyDefaults()
    {
        if (string.IsNullOrEmpty(completionType))
            completionType = "None";
        if (string.IsNullOrEmpty(completionMode))
            completionMode = "View";
    }
}

[Serializable]
public class Mission : DatableEntity
{
    public string identifier;
    public string title;
    public string description;
    public string completionType;
    public string completionMode;
    public string activationType;
    public int activationThreshold;
    public int completionThreshold;
    public int currentValue;

    public string deadline;
    public string progressInfo;

    public bool completed;

    // Legacy fields kept for retrocompatibility with saves written before
    // completionType/completionMode/completionThreshold/currentValue existed.
    // New saves write zeros; old clients ignore the extra fields.
    public int type;
    public int mode;
    public int threshold;
    public int counter;

    public Mission() { }

    // Each SIP needs its own copy: progress fields (currentValue, completed) are per SIP.
    public Mission Clone()
    {
        return (Mission)MemberwiseClone();
    }

    public Mission(string title)
    {
        this.title = title;
    }

    public bool Compare(string missionMode, ActionMode elementMode)
    {
        return true;//change
    }
    public void SetComplete(bool v)
    {
        this.completed = v;
    }
    public bool IsComplete()
    {
        return completed;
    }
    public void UpdateLanguage(string title, string description)
    {
        this.title = title;
        this.description = description;
    }
    public void NormalizeLegacy()
    {
        // Post-load normalization for saves written before completionType/
        // completionMode/completionThreshold/currentValue existed.
        if (string.IsNullOrEmpty(completionType))
            completionType = "None";
        if (string.IsNullOrEmpty(completionMode))
            completionMode = mode == 1 ? "Interaction"
                           : mode == 2 ? "Creation" : "View";
        if (completionThreshold == 0 && threshold > 0)
            completionThreshold = threshold;
        if (currentValue == 0 && counter > 0)
            currentValue = counter;
    }
}
[Serializable]
public class Phase
{
    public string creationDate;
    public string name;
    public string startDate;
    public bool active;
    public string id;
    public List<string> sessionIDs = new();

    public List<Session> GetSessions()
    {
        sessionIDs ??= new();
        List<Session> phaseSessions = new();
        foreach (string sid in sessionIDs)
        {
            phaseSessions.Add(SaveManager.currentSIP.FindSession(sid));
        }
        return phaseSessions;
    }

    //public Phase() { startDate = DateTime.UtcNow.ToString(); active = true; id = SaveManager.RandomID(SaveManager.IDLength); }
    public Phase(string name) { this.name = name;  }
    public void Activate()
    {
        this.active = true;
        startDate = SaveManager.InvariantDateNow();
    }
}

[Serializable]
public class Session : DatableEntity
{
    public string id;
    public int sessionNumber;
    public bool active;
    public int order;
    public string title;
    public string startDate;
    public string restartDate;
    public string endDate;
    public string duration;
    public string cumulativeDuration;
    public string description;
    //public List<Stakeholder> stakeholders;
    public List<StakeholderType> stakeholderTypes = new();

    //public List<string> associatedInstanceIDs;
    public Session() { stakeholderTypes = new(); SetCreationDate(); }
    public Session(DateTime startDate) { this.id = Identification.RandomIDRobust(); stakeholderTypes = new(); SetCreationDate();}

    public void CloseSession(DateTime endDate) { this.endDate = endDate.ToString(); }

    // Adds one activity period to the running total; both are invariant TimeSpan strings.
    public static string AddDuration(string cumulative, string duration)
    {
        TimeSpan total = string.IsNullOrEmpty(cumulative) ? TimeSpan.Zero : SaveManager.InvariantSpanParse(cumulative);
        return (total + SaveManager.InvariantSpanParse(duration)).ToString();
    }

    public void UpdateData(string title, string description)
    {
        this.title = title;
        this.description = description;
    }
    public void SetCreationDate()
    {
        this.creationDate = SaveManager.InvariantDateNow();
        this.startDate = this.creationDate;
        this.restartDate = this.startDate;
    }
    //public void AddStakeholder(Stakeholder sh)
    //{
    //    stakeholders ??= new();
    //    if (stakeholders.Find(x=>x.type == sh.type) == null)
    //        stakeholders.Add(sh);
    //}
    public void AddStakeholderType(StakeholderType sh)
    {
        stakeholderTypes ??= new();
        if (stakeholderTypes.Find(x => x.type == sh.type) == null)
            stakeholderTypes.Add(sh);
    }
    public StakeholderType GetStakeholderType(string type)
    {
        return stakeholderTypes?.Find(x => x.type == type);
    }
    //public void RemoveStakeholder(Stakeholder sh)
    //{

    //    stakeholders.RemoveAll(s => s.type == sh.type);
    //}
    public void RemoveStakeholderType(StakeholderType sh)
    {

        stakeholderTypes ??= new();
        stakeholderTypes?.RemoveAll(s => s.type == sh.type);
    }
}

[Serializable]
public class HexagonInfo
{
    public Vector2 pos;
    public Vector2 coord;
}


[Serializable]
public class SIP : DatableEntity
{
    public string id;
    public string inviteCode;
    public string title;
    public string description;
    public bool pub;
    public bool complete;
    public string health;
    public string streak;
    public string lastActivity;
    public string pause;
    public bool posted;
    public string picturePath;
    public List<Phase> phases = new();
    public List<Ingredient> ingredients = new();
    public List<Session> sessions = new();
    public List<Mission> activeMissions;
    public List<Mission> customMissions;
    public Template template;
    public List<StakeholderType> stakeholderTypes = new();
    //public List<Stakeholder> stakeholders;
    public List<User> associatedUsers = new();
    public int formed;
    public bool reloaded;
    public string favTimelineView;
    public int likes;
    public SESAM sesam;
    public List<Badge> activeBadges = new();
    public List<string> exploredIngredients = new(); // codes of the ingredients opened at least once

    public SIP (Account creator)
    {
        id = Identification.RandomIDRobust();
        inviteCode = Identification.RandomIntelligible();

        associatedUsers = new();

        //Legacy sips compatibility
        if (creator == null)
            creator = SaveManager.currentSession.currentAccount;
        //

        User owner = new(creator.username, Role.sipowner);
        associatedUsers.Add(owner);

        ingredients = new List<Ingredient>
        {
            new("people"),
            new("incentives"),
            new("equipment"),
            new("economic"),
            new("political"),
            new("data"),
            new("communication"),
            new("legal aspects"),
            new("knowledge"),
            new("smartness"),
            new("hardware"),
            new("digital"),
            new("sustainability")
        };
        phases = new List<Phase>
        {
            new("Stakeholder mapping"),
            new("Problem definition"),
            new("Problem solution")
        };

        ActivatePhase(phases[0]);
        sessions = new();
        health = "good_health";
        streak = TimeSpan.Zero.ToString();
        template = new();
        //stakeholders = new();
        stakeholderTypes = new();
        activeMissions = new List<Mission>();
        customMissions = new List<Mission>();
        activeBadges = new List<Badge>();
        formed = 1;
    }

    public void AddIngredient(Ingredient ing)
    {
        ingredients ??= new();
        if (ingredients.Find(x => x.name == ing.name) == null)
            ingredients.Add(ing);
    }
    public void SetPublic(bool val)
    {
        pub = val;
    }
    public bool IsPublic() { return pub; }
    public void SetTitle(string title)
    {
        this.title = title;
    }

    public void SetDescription(string description)
    {
        this.description = description;
    }


    public void SetCreationDate()
    {
        creationDate = SaveManager.InvariantDateNow();
    }
    public string GetCreationDate()
    {
        return creationDate;
    }
    public string GetTitle()
    {
        return title;
    }
    public string GetDescription()
    {
        return description;
    }
    public void AddAccountAsUser(Account a, Role role)
    {
        AddUser(new User(a.username, role));
    }
    public void AddUser(User u)
    {       
        associatedUsers ??= new();
        if (associatedUsers.Find(x=>x.username == u.username) != null) 
            return;
        associatedUsers.Add(u);
    }

    public void RemoveUser(User u)
    {
        associatedUsers ??= new();
        var found = associatedUsers.Find(x => x.username == u.username);
        if (found != null)
            associatedUsers.Remove(found);
        
        API.DeleteInvitedUser(this, u.username);
    }

    public string GetInviteCode()
    {
        return inviteCode;
    }

    public void UpdateInviteCode(string code)
    {
        inviteCode = code;
        API.PutInviteCode(this, code);
    }
    public Session FindSession(string sid)
    {
        sessions ??= new();
        return sessions.Find(x => x.id == sid);
    }
    public void ActivatePhase(Phase p)
    {
        phases ??= new();
        foreach (Phase pi in phases)
        {
            pi.active = false;
        }
        p.Activate();
    }
    public List<Instance> GetAllInstances()
    {
        ingredients ??= new();
        List<Instance> instances = new();
        foreach (Ingredient ing in ingredients)
        {
            if (ing == null) continue;
            ing.instances ??= new();
            instances.AddRange(ing.instances);
        }
        return instances;
    }
    public List<Mission> GetCustomMissions()
    {
        customMissions ??= new();
        return customMissions;
    }
    public Mission GetCustomMission(string identifier)
    {
        return GetCustomMissions().Find(x=>x.identifier == identifier);
    }
    // BADGE-6: completed standard missions, plus custom ones when asked ("Superhero").
    public int GetCompletedMissionCount(bool includeCustom)
    {
        int count = 0;
        if (activeMissions != null)
            foreach (Mission m in activeMissions)
                if (m != null && m.IsComplete()) count++;
        if (includeCustom && customMissions != null)
            foreach (Mission m in customMissions)
                if (m != null && m.IsComplete()) count++;
        return count;
    }
    public List<Session> GetSessions()
    {
        sessions ??= new();
        return sessions;
    }
    //public List<Stakeholder> GetStakeholders()
    //{
    //    return stakeholders;
    //}
    public Phase GetCurrentPhase()
    {
        phases ??= new();
        return phases.Find(x => x.active == true);
    }

    public int GetStakeholderCount()
    {
        return stakeholderTypes?.Count() ?? 0;
    }
    public int GetSessionCount()
    {
        sessions ??= new();
        return sessions.Count();
    }
    public int GetInstanceCount()
    {
        ingredients ??= new();
        int i = 0;
        foreach (Ingredient ing in ingredients)
        {
            if (ing == null) continue;
            ing.instances ??= new();
            i += ing.instances.Count();
        }
        return i;
    }
    public int GetCreatedCategoryCount()
    {
        ingredients ??= new();
        int count = 0;
        foreach (Ingredient ing in ingredients)
        {
            if (ing == null) continue;
            ing.instances ??= new();
            if (ing.instances.Count > 0)
                count++;
        }
        return count;
    }
    // Opened at least once, or already containing instances (saves from before exploredIngredients existed).
    public int GetExploredCategoryCount()
    {
        ingredients ??= new();
        exploredIngredients ??= new();
        return ingredients.Count(ing => ing != null &&
            (ing.instances?.Count > 0 || exploredIngredients.Contains(Ingredient.GetCode(ing.name))));
    }
    // True if the ingredient had not been opened before.
    public bool MarkExplored(Ingredient ingredient)
    {
        exploredIngredients ??= new();
        string code = Ingredient.GetCode(ingredient.name);
        if (exploredIngredients.Contains(code)) return false;
        exploredIngredients.Add(code);
        return true;
    }
    public int GetInstanceCount(string ingredientCode)
    {
        ingredients ??= new();
        var found = ingredients.Find(x => x.name.Split(' ')[0].ToLower() == ingredientCode.Split(' ')[0].ToLower());
        if (found == null) return 0;
        found.instances ??= new();
        return found.instances.Count;
    }
    public void RemoveSession(Session s)
    {
        sessions ??= new();
        if (sessions.Find(x => x == s) != null)
            sessions.Remove(s);
        SaveManager.Save();
    }

    public Session GetActiveSession()
    {
        sessions ??= new();
        Session s = null;
        s = sessions.Find(x => x.active == true);
        return s;
    }

    public Ingredient GetIngredient(string ing)
    {
        ingredients ??= new();
        Ingredient i = ingredients.Find(x => x.name.Split(' ')[0].ToLower() == ing.Split(' ')[0].ToLower());
        if (i == null)
        {
            string fullName = Ingredient.GetFullNameFromCode(ing);
            i = ingredients.Find(x => x.name.ToLower() == fullName.ToLower());
        }
        return i;
    }

    public void AddSession(Session s)
    {
        sessions ??= new();
        sessions.Add(s);
    }
    public void AddInstance(Ingredient ing, Instance inst)
    {
        ing.AddInstance(inst);
    }
    public void RemoveInstance(Ingredient ing, Instance inst)
    {
        ing.RemoveInstance(inst);
    }

    public string CalculateHealth()
    {
        TimeSpan pause = CalculatePause();
        return pause < TimeSpan.FromDays(7) ? "good_health" : "bad_health";
    }
    public TimeSpan CalculatePause()
    {
        if (string.IsNullOrEmpty(GetLastActivity()))
        {
            SetLastActivity(DateTime.UtcNow);
            return TimeSpan.Zero;
        }

        return DateTime.UtcNow - DateTime.Parse(GetLastActivity());
    }

    public string GetPauseInDays()
    {
        //SetPause();
        DateTime now = DateTime.UtcNow;
        DateTime last = new();
        if (!string.IsNullOrEmpty(GetLastActivity()))
        {
            last = DateTime.Parse(GetLastActivity(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
            return ((int)Math.Ceiling((now - last).TotalDays)).ToString();
        }
        else
            return "0";

    }
    public string CalculateStreak()
    {
        return "";
    }

    public string GetLastActivity()
    {
        return lastActivity;
    }

    public void SetLastActivity(DateTime date)
    {
        lastActivity = date.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);
    }


    public void SetLastActivity(string date)
    {
        lastActivity = date;
    }
    public string GetHealth()
    {
        return health;
    }

    public string GetStreak()
    {
        return streak;
    }

    public void SetStreak()
    {
        streak = CalculateStreak();
    }
    public void SetHealth()
    {
        health = CalculateHealth();
    }

    //public void AddStakeholder(Stakeholder stakeholder)
    //{
    //    stakeholders ??= new();
    //    stakeholders.Add(stakeholder);
    //    SaveManager.AddStakeholder(SaveManager.currentSIP,stakeholder);
    //}
    public void AddStakeholderType(StakeholderType stakeholder) //the type is the category. More generic and privacy-compliant than stakeholder
    {
        stakeholderTypes ??= new();
        stakeholderTypes.Add(stakeholder);
    }

    public bool StakeholderTypeExists(string type)
    {
        if (stakeholderTypes == null)
            return false;
        if (stakeholderTypes.Find(x => x.type == type) != null)
            return true;
        return false;
    }

    public List<StakeholderType> GetStakeholderTypes()
    {
        stakeholderTypes ??= new();
        return stakeholderTypes;
    }
    public void RemoveStakeholderType(StakeholderType stakeholder)
    {
        stakeholderTypes ??= new();
        sessions ??= new();
        if (stakeholderTypes.Contains(stakeholder))
        {
            stakeholderTypes.Remove(stakeholder);
            foreach (Session s in sessions)
            {
                if (s == null) continue;
                s.stakeholderTypes ??= new();
                s.stakeholderTypes.Remove(stakeholder);
            }
        }
    }
    //public void RemoveStakeholder(Stakeholder stakeholder)
    //{
    //    if (stakeholders?.Contains(stakeholder) == true)
    //    {
    //        stakeholders.Remove(stakeholder);
    //        foreach (Session s in sessions)
    //        {
    //            s.stakeholders?.Remove(stakeholder);
    //        }
    //        SaveManager.RemoveStakeholder(SaveManager.currentSIP, stakeholder);
    //    }
    //}

    public void AddCustomMission(Mission mission)
    {
        customMissions ??= new();
        customMissions.Add(mission);
    }
    public void RemoveCustomMission(Mission mission)
    {
        customMissions?.Remove(mission);
    }

    public void AddStakeholderTypeToSession(Session s, StakeholderType sh)
    {
        s.AddStakeholderType(sh);
    }
    public void RemoveStakeholderTypeFromSession(Session s, StakeholderType sh)
    {
        s.RemoveStakeholderType(sh);
    }

    public void UpdateSessionData(Session s, string title, string description)
    {
        s.UpdateData(title, description);
    }

    public List<User> GetCodesigners()
    {
        return associatedUsers?.Where(x=>x.role == Role.codesigner).ToList();
    }

    public List<Ingredient> GetIngredients()
    {
        ingredients ??= new();
        return ingredients;
    }

    public User GetCurrentAccountInSIP()
    {
        associatedUsers ??= new();
        User currentUser = associatedUsers.Find(x => x.username == SaveManager.currentSession.currentAccount.username);
        return currentUser;
    }

    public bool IsCurrentAccountInSIP()
    {
        associatedUsers ??= new();
        User currentUser = associatedUsers.Find(x => x.username == SaveManager.currentSession.currentAccount.username);
        if (currentUser == null)
            return false;
        else
            return true;
    }
    public bool IsCurrentAccountOwner()
    {
        associatedUsers ??= new();
        User currentUser = associatedUsers.Find(x => x.username == SaveManager.currentSession.currentAccount.username);
        if (currentUser == null)
            return false;
        if (currentUser.role == Role.sipowner)
            return true;
        else
            return false;
    }
}
[Serializable]
public class Tutorial
{
    public string id;
    public string title;
    public List<string> paragraphs;
}

[Serializable]
public class UserPreferences
{
    public string language;
    public bool privacyTermsViewed;
    public bool privacyTermsAccepted;
    public List<string> completedTutorials;

    public UserPreferences()
    {
        completedTutorials = new();
        language = "en";
    }
}

[Serializable]
public class Save
{
    public Account currentAccount;
    public UserPreferences userPreferences;
    public List<SIP> SIPs = new();
    public List<SIP> publishedSIPs = new();
    public List<User> activeUsers = new();

    public Save()
    {
        currentAccount = new();
        userPreferences = new();
        SIPs = new();
        publishedSIPs = new();
    }

    public void AddSIP(SIP sip)
    {
        SIPs ??= new();
        SIPs.Add(sip);
    }
    public void AddInvitedSIPRange(List<SIP> sipsToAdd)
    {
        SIPs ??= new();
        foreach (SIP sipToAdd in sipsToAdd)
        {
            if (SIPs.Find(s => s.id == sipToAdd.id) == null)
            {
                sipToAdd.AddAccountAsUser(SaveManager.currentSession.currentAccount, Role.codesigner);
                SIPs.Add(sipToAdd);
            }
        }
    }
    public void RemoveSIP(SIP sip)
    {
        SIPs ??= new();
        SIPs.Remove(sip);
    }

    public SIP GetSIP(string id)
    {
        SIPs ??= new();
        return SIPs.Find(x=> x.id == id);
    }
}

[Serializable]
public class Ingredient
{
    private static List<string> fullIngredientList = new List<string> { "people", "incentives", "equipment and physical infrastructures", "economic enablers", "political enablers", "data", "communication and training", "digital apps", "hardware and digital infrastructures", "legal aspects", "knowledge", "smartness assessment", "further assessments", "environmental sustainability" };
    public static Dictionary<string, string> ingcodes = new Dictionary<string, string>()
    {
        { "people","people" },
        { "incentives","incentives" },
        { "equipment and physical infrastructures","equipment" },
        { "economic enablers","economic" },
        { "political enablers","political" },
        { "data","data" },
        { "communication and training","communication" },
        { "digital apps","digital" },
        { "hardware and digital infrastructures","hardware" },
        { "legal aspects","legal" },
        { "knowledge","knowledge" },
        { "further assessment","smartness" },
        { "further assessments","further" },
        { "environmental sustainability", "sustainability" },
        { "smartness assessment", "smartness" } // ING-1: full name stored by old saves; keep last (GetFullNameFromCode)
    };
    public string name;
    public bool active;
    [System.NonSerialized]
    public Vector3 pos;
    [System.NonSerialized]
    public Color color;
    public List<Instance> instances = new();

    public Ingredient() { instances = new(); }
    public Ingredient(string name)
    {
        this.name = name;
        instances = new();
        active = true;
    }

    public static string GetCode(string name)
    {
        if (name.ToLower().Contains("smartness"))
            name = "further";
        //check if key is in dictionary
        if (ingcodes.ContainsKey(name.ToLower()))
        {
            return ingcodes[name.ToLower()];
        }
        else
        {
            return name.ToLower();
        }
    }

    public int GetInstanceCount()
    {
        instances ??= new();
        return instances.Count;
    }

    public int GetInstanceCountPerSession(int session)
    {
        instances ??= new();
        int i = 0;
        foreach (Instance inst in instances)
        {
            if (inst.sessionNumber == session)
                i++;
        }
        return i;
    }
    public bool SessionHasInstancesInIngredient(int session)
    {
        instances ??= new();
        int i = 0;
        foreach (Instance inst in instances)
        {
            if (inst.sessionNumber == session)
                i++;
        }
        return i > 0;
    }

    public void RemoveInstance(Instance i)
    {
        instances ??= new();
        //Safer
        Instance inst = instances.Find(x => x.id == i.id);
        instances.Remove(inst);
    }

    public void AddInstance(Instance i)
    {
        instances ??= new();
        instances.Add(i);
    }

    public static List<string> GetIngredientFullListCaseSafe()
    {
        //this method returns the full list of ingredients in lower case, for comparison purposes.
        var list = new List<string>();
        foreach (var ingredient in fullIngredientList)
        {
            list.Add(ingredient.ToLower());
        }
        return list;
    }

    public static List<string> GetIngredientFullList()
    {
        return fullIngredientList;
    }
    public static List<string> GetIngredientCodesFullList()
    {
        //this return a string list of the codes of the ingredients, for comparison purposes.
        // ING-1: distinct, since two legacy names map to "smartness".
        return ingcodes.Values.Distinct().ToList();
    }
    public static string GetTranslationFromFullName(string fullName)
    {
        return Localization.CapGet($"ing_{GetCode(fullName)}");
    }

    public static string GetFullNameFromCode(string code)
    {
        return ingcodes.FirstOrDefault(x => x.Value == code).Key;
    }

    public static string GetTranslationFromCode(string code)
    {
        // ING-1: codes, full names and legacy names all go through GetCode ("smartness" -> "further").
        return Localization.CapGet("ing_" + GetCode(code ?? ""));
    }
}

[Serializable]
public class Pos
{
    public float x;
    public float y;
    public float z;
    public Pos(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
    public Pos(Vector3 v) { this.x = v.x; this.y = v.y; this.z = v.z; }
    public Pos() { }
}

[Serializable]
public class Instance : DatableEntity
{
    public string id;
    public string name;
    public string description;
    public List<string> linkedInstances;
    public Pos pos;
    public bool active;
    public int sessionNumber;
    public DateTime timestamp;
    public string ingredientCategory; //add api

    public Instance()
    {
    }
}


[Serializable]
public class User : DatableEntity
{
    public string username;
    public Role role;
    //public Stakeholder stakeholderType;
    public bool blocked;
    public User() { username = "User"; }
    public User(APIUser u)
    {
        username = u.invitedUser;
        blocked = false;
        role = Role.codesigner;
    }
    public User(string username, Role role) { this.username = username; this.role = role; }

    public int GetPrivilegeLevel()
    {
        return (int)role;
    }

    public void SetPrivilegeLevel(Role role)
    {
        this.role = role;
    }

    public void SetUsername(string username)
    {
        this.username = username;
    }
}