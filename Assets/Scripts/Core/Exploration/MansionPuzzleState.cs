using System;
using System.Linq;

/// <summary>Round-owned rules. No Unity, input, UI or network dependency.</summary>
public sealed class MansionPuzzleState
{
    public enum Item { Key1, Key2, Key3, Hammer, Fuse, CodeNote, Healing }
    public const int Capacity = 3;
    private readonly Item?[] slots = new Item?[Capacity];
    public Item? Slot(int index) => index >= 0 && index < Capacity ? slots[index] : null;
    public bool HealingUsed { get; private set; }
    public int Count => slots.Count(s => s.HasValue);
    private bool CanCollect(Item item) => (int)item >= 0 && (int)item <= (int)Item.Healing && !Escaped && !Has(item)
        && !(item == Item.Healing && HealingUsed)
        && !(item == Item.Fuse && Powered) && !(item == Item.Key1 && safes[0])
        && !(item == Item.Key2 && (!safes[0] || safes[1])) && !(item == Item.Key3 && !safes[1]);
    private readonly bool[] safes = new bool[2], boards = new bool[2], doors = new bool[2], codes = new bool[2];
    public string Code { get; }
    public bool Powered { get; private set; }
    public bool CodeAccepted(int route) => route >= 0 && route < 2 && codes[route];
    public bool Escaped { get; private set; }
    public int EscapeRoute { get; private set; } = -1;
    // Read model only. The network adapter calls this exclusively on a non-authoritative replica.
    public int PresentationBits
    {
        get { int bits=(Powered?1:0)|(Escaped?2:0)|(HealingUsed?4:0);for(int i=0;i<2;i++){if(safes[i])bits|=1<<(3+i);if(boards[i])bits|=1<<(5+i);if(codes[i])bits|=1<<(7+i);if(doors[i])bits|=1<<(9+i);}return bits; }
    }
    public void ReadPresentation(int bits,int route,int slot0,int slot1,int slot2)
    {
        Powered=(bits&1)!=0;Escaped=(bits&2)!=0;HealingUsed=(bits&4)!=0;EscapeRoute=route;
        int[] values={slot0,slot1,slot2};for(int i=0;i<3;i++)slots[i]=values[i]>=0&&values[i]<=6?(Item?)values[i]:null;
        for(int i=0;i<2;i++){safes[i]=(bits&(1<<(3+i)))!=0;boards[i]=(bits&(1<<(5+i)))!=0;codes[i]=(bits&(1<<(7+i)))!=0;doors[i]=(bits&(1<<(9+i)))!=0;}
    }
    public MansionPuzzleState(string code)
    {
        if (code == null || code.Length != 4) throw new ArgumentException("Four digits required");
        foreach (char c in code) if (c < '0' || c > '9') throw new ArgumentException("Digits only");
        Code = code;
    }
    public bool Has(Item item) => slots.Any(s => s == item);
    public bool Collect(Item item)
    {
        if (!CanCollect(item)) return false;
        int index = Array.FindIndex(slots, s => !s.HasValue);
        if (index < 0) return false;
        slots[index] = item; return true;
    }
    // Physics and target validation precede this atomic slot mutation in the round adapter.
    public bool Replace(int index, Item incoming)
    {
        if (index < 0 || index >= Capacity || !slots[index].HasValue || !CanCollect(incoming)) return false;
        slots[index] = incoming; return true;
    }
    private bool Consume(Item item)
    {
        int index = Array.FindIndex(slots, s => s == item);
        if (index < 0) return false;
        slots[index] = null; return true;
    }
    public bool ConsumeHealing()
    {
        if (Escaped || HealingUsed || !Consume(Item.Healing)) return false;
        HealingUsed = true; return true;
    }
    public bool SafeOpened(int index) => index >= 0 && index < 2 && safes[index];
    public bool OpenSafe(int index)
    {
        if (Escaped || index < 0 || index > 1 || safes[index] || !Has(index == 0 ? Item.Key1 : Item.Key2)) return false;
        Consume(index == 0 ? Item.Key1 : Item.Key2);
        safes[index] = true; return true;
    }
    public bool InsertFuse()
    {
        if (Escaped || Powered || !Consume(Item.Fuse)) return false;
        Powered = true; return true;
    }
    public bool SubmitCode(int route, string code)
    {
        if (Escaped || route < 0 || route > 1 || !Powered || code != Code) return false;
        codes[route] = true; return true;
    }
    public bool BoardBroken(int route) => route >= 0 && route < 2 && boards[route];
    public bool BreakBoards(int route)
    {
        if (Escaped || route < 0 || route > 1 || boards[route] || !Has(Item.Hammer)) return false;
        boards[route] = true; return true;
    }
    public bool SharedRequirements => safes[0] && safes[1] && Has(Item.Key3) && Has(Item.CodeNote) && Powered;
    public bool DoorOpened(int route) => route >= 0 && route < 2 && doors[route];
    public bool OpenDoor(int route)
    {
        if (Escaped || route < 0 || route > 1 || !SharedRequirements || !codes[route] || !boards[route] || doors[route]) return false;
        doors[route] = true; return true;
    }
    public bool Escape(int route)
    {
        if (Escaped || !DoorOpened(route)) return false;
        Escaped = true; EscapeRoute = route; return true;
    }
}
