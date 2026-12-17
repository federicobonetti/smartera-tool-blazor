using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using Newtonsoft.Json;
using UnityEngine;

[AttributeUsage(AttributeTargets.Field)]
public class PrivilegeAttribute : Attribute
{
    public int Level { get; }

    public PrivilegeAttribute(int level)
    {
        Level = level;
    }
}

public enum Role { admin = 0, sipmanager = 5, sipowner = 10, leadcodesigner = 19, codesigner = 20, participant = 29, guest = 99, viewer = 100 }

public enum AccountType { pilot, google, guest }

public static class PrivilegeManager
{
    public static int GetActionPrivilege(ActionMode action)
    {
        FieldInfo fieldInfo = action.GetType().GetField(action.ToString());
        PrivilegeAttribute attribute = Attribute.GetCustomAttribute(fieldInfo, typeof(PrivilegeAttribute)) as PrivilegeAttribute;
        return attribute?.Level ?? 0;
    }

    public static bool CurrentAccountPrivilegeMatch(ActionMode action)
    {
        return PrivilegeMatch(action, SaveManager.currentSIP.GetCurrentAccountInSIP());
    }

    public static bool PrivilegeMatch(ActionMode action, User accountInSIP)
    {
        int requiredLevel = GetActionPrivilege(action);
        return accountInSIP.GetPrivilegeLevel() <= requiredLevel;
    }
}
