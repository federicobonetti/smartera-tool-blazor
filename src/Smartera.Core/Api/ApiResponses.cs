using System;
using System.Collections.Generic;

// Copied from Unity's API.cs: the server returns bare JSON lists, which are read wrapped in these objects.
[Serializable]
public class SIPArrayResponse
{
    public List<SIP> sips;

    public SIPArrayResponse()
    {
        sips = new();
    }
}

[Serializable]
public class InvitedUsersArrayResponse
{
    public List<APIUser> users;
}
