using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using Newtonsoft.Json;
using UnityEngine;

[Serializable]
public class APIUser
{
    public string id;
    public string owner;
    public string sipId;
    public string invitedUser;
}
