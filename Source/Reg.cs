using ChainFX;
using ChainFX.Data;

namespace ChainSee;

/// 
/// A geographic or functional division.
/// 
public class Reg : DbEntity, IKeyed<short>
{
    public static readonly Reg Empty = new();

    public const short
        TYP_DIV = 1, // division scope 11 - 59
        TYP_SEC = 2; // sector 1 - 9

    public static readonly Map<short, string> Typs = new()
    {
        { TYP_DIV, "区划" },
        { TYP_SEC, "版块" },
    };

    internal short id;
    internal short sort;

    public override void Read(ISource s, short msk = 0xff)
    {
        base.Read(s, msk);

        if ((msk & MSK_ID) == MSK_ID)
        {
            s.Get(nameof(id), ref id);
        }

        s.Get(nameof(sort), ref sort);
    }

    public override void Write(ISink s, short msk = 0xff)
    {
        base.Write(s, msk);

        if ((msk & MSK_ID) == MSK_ID)
        {
            s.Put(nameof(id), id);
        }

        s.Put(nameof(sort), sort);
    }

    public short Key => id;

    public int? GroupKey => null;

    public short Sort => sort;

    public bool IsSector => typ == TYP_SEC;

    public bool IsDiv => typ == TYP_DIV;

    public override string ToString() => name;
}