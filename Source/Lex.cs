using ChainFX;
using ChainFX.Data;

namespace ChainSee;

/// 
/// A tag associated to items..
/// 
public class Lex : DbEntity, IKeyed<short>
{
    public static readonly Lex Empty = new();

    public const short
        TYP_TAG = 1,
        TYP_HOT = 2;

    public static readonly Map<short, string> Typs = new()
    {
        { TYP_TAG, "商品标签" },
        { TYP_HOT, "平台热词" },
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

        if ((msk & MSK_EDIT) == MSK_EDIT)
        {
            s.Get(nameof(sort), ref sort);
        }
    }

    public override void Write(ISink s, short msk = 0xff)
    {
        base.Write(s, msk);

        if ((msk & MSK_ID) == MSK_ID)
        {
            s.Put(nameof(id), id);
        }

        if ((msk & MSK_EDIT) == MSK_EDIT)
        {
            s.Put(nameof(sort), sort);
        }
    }

    public short Key => id;

    public int? GroupKey => null;

    public override string ToString() => name;

    public bool IsTag => typ == TYP_TAG;

    public bool IsHot => typ == TYP_HOT;
}