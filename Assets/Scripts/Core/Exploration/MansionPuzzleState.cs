using System;
using System.Collections.Generic;

/// <summary>Round-owned rules. No Unity, input, UI or network dependency.</summary>
public sealed class MansionPuzzleState
{
    public enum Item { Key1, Key2, Key3, Hammer, Fuse, CodeNote }
    private readonly HashSet<Item> inventory = new();
    private readonly bool[] safes = new bool[2], boards = new bool[2], doors = new bool[2], codes = new bool[2];
    public string Code { get; }
    public bool Powered { get; private set; }
    public bool CodeAccepted(int route) => route >= 0 && route < 2 && codes[route];
    public bool Escaped { get; private set; }
    public int EscapeRoute { get; private set; } = -1;
    public MansionPuzzleState(string code)
    {
        if (code == null || code.Length != 4) throw new ArgumentException("Four digits required");
        foreach (char c in code) if (c < '0' || c > '9') throw new ArgumentException("Digits only");
        Code = code;
    }
    public bool Has(Item item) => inventory.Contains(item);
    public bool Collect(Item item) => (int)item>=0 && (int)item<=5 && !Escaped && !(item == Item.Fuse && Powered)
        && !(item == Item.Key2 && !safes[0]) && !(item == Item.Key3 && !safes[1]) && inventory.Add(item);
    public bool SafeOpened(int index) => index >= 0 && index < 2 && safes[index];
    public bool OpenSafe(int index)
    {
        if (Escaped || index < 0 || index > 1 || safes[index] || !Has(index == 0 ? Item.Key1 : Item.Key2)) return false;
        safes[index] = true; return true;
    }
    public bool InsertFuse()
    {
        if (Escaped || Powered || !inventory.Remove(Item.Fuse)) return false;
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
    public bool SharedRequirements => safes[0] && safes[1] && Has(Item.Key1) && Has(Item.Key2)
        && Has(Item.Key3) && Has(Item.CodeNote) && Powered;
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
