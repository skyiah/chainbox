using ChainFX;
using ChainFX.Data;
using ChainFX.Web;

namespace ChainSee;

public class User : DbEntity, IPrincipal
{
    public static readonly User Empty = new();

    public static readonly Map<short, string> Typs = new()
    {
        { 0, null },
        { 1, "生态农艺师" },
        { 11, "农贸规划师" },
        { 21, "营养师" },
    };


    public const short
        ROL_VST = 0b000001, // visit
        ROL_FAC = 0b000011, // facility
        ROL_OPR = 0b000101, // operation
        ROL_OPR_FAC = ROL_OPR | ROL_FAC,
        ROL_MGT = 0b111111; // management

    public static readonly Map<short, string> Roles = new()
    {
#if EN
        { ROL_FAC, Facility },
        { ROL_OPR, "Operation" },
        { ROL_OPR_FAC, "Operation＋Facility" },
        { ROL_MGT, "Management" },
#else
        { ROL_FAC, "设施" },
        { ROL_OPR, "业务" },
        { ROL_OPR_FAC, "业务＋设施" },
        { ROL_MGT, "管理" },
#endif
    };


    internal int id;
    internal string tel;
    internal string addr;
    internal string im;

    // later
    internal string credential;
    internal short admly;
    internal short oply;
    internal int orgid;
    internal int refid;
    internal bool priv;
    internal bool icon;

    public override void Read(ISource s, short msk = 0xff)
    {
        base.Read(s, msk);

        if ((msk & MSK_ID) == MSK_ID)
        {
            s.Get(nameof(id), ref id);
        }

        if ((msk & MSK_BORN) == MSK_BORN)
        {
            s.Get(nameof(tel), ref tel);
            s.Get(nameof(im), ref im);
            s.Get(nameof(refid), ref refid);
        }

        if ((msk & MSK_LATER) == MSK_LATER)
        {
            s.Get(nameof(addr), ref addr);
            s.Get(nameof(credential), ref credential);
            s.Get(nameof(admly), ref admly);
            s.Get(nameof(orgid), ref orgid);
            s.Get(nameof(oply), ref oply);
            s.Get(nameof(priv), ref priv);
            s.Get(nameof(icon), ref icon);
        }
    }

    public override void Write(ISink s, short msk = 0xff)
    {
        base.Write(s, msk);

        if ((msk & MSK_ID) == MSK_ID)
        {
            s.Put(nameof(id), id);
        }

        if ((msk & MSK_BORN) == MSK_BORN)
        {
            s.Put(nameof(tel), tel);
            s.Put(nameof(im), im);
            if (refid > 0) s.Put(nameof(refid), refid);
            else s.PutNull(nameof(refid));
        }

        if ((msk & MSK_LATER) == MSK_LATER)
        {
            s.Put(nameof(addr), addr);
            s.Put(nameof(credential), credential);
            s.Put(nameof(admly), admly);
            s.Put(nameof(orgid), orgid);
            s.Put(nameof(oply), oply);
            s.Put(nameof(priv), priv);
            s.Put(nameof(icon), icon);
        }
    }

    public int Key => id;

    public int? GroupKey => null;

    public string Credential => credential;

    public bool IsCertified => typ >= 1;

    public bool HasAdm => admly > 0;

    public bool HasOp => oply > 0 && orgid > 0;

    public bool HasAdmlyMgt => (admly & ROL_MGT) == ROL_MGT;

    public override string ToString() => name;


    //
    // state

    public const short
        STA_ORDI = 1,
        STA_OP = 2;

    public override short ToState()
    {
        short v = 0;
        if (orgid > 0)
        {
            if (credential != null)
            {
                v |= STA_OP;
            }
        }
        else
        {
            v |= STA_ORDI;
        }

        return v;
    }

    public bool IsStationOp => admly > 0 || orgid > 0;
}