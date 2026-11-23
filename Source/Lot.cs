using System;
using ChainFX;

namespace ChainSee;

/// <summary>
/// A batch lot of goods.
/// </summary>
public struct Lot : IPersist
{
    internal int itemid;

    internal short seq;

    internal DateTime created;

    internal string creator;

    internal int nstart;

    internal int nend;

    public void Read(ISource s, short msk = 255)
    {
        s.Get(nameof(itemid), ref itemid);
        s.Get(nameof(seq), ref seq);
        s.Get(nameof(created), ref created);
        s.Get(nameof(creator), ref creator);
        s.Get(nameof(nstart), ref nstart);
        s.Get(nameof(nend), ref nend);
    }

    public void Write(ISink s, short msk = 255)
    {
        s.Put(nameof(itemid), itemid);
        s.Put(nameof(seq), seq);
        s.Put(nameof(created), created);
        s.Put(nameof(creator), creator);
        s.Put(nameof(nstart), nstart);
        s.Put(nameof(nend), nend);
    }
}