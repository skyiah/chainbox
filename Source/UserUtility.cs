using System;
using System.Diagnostics;
using System.IO;
using ChainFX;

namespace ChainBox;

public static class UserUtility
{
    public const string FILE = "data/user";

    public static User Select()
    {
        var o = PersistUtility.FileToObject<User>(FILE);
        return o;
    }

    public static bool Upsert(User o)
    {
        try
        {
            string s = o.Stringify();
            File.WriteAllText(FILE, s);
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex.Message);
        }
        return false;
    }
}