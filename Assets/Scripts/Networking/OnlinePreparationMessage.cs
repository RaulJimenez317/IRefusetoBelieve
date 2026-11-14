using System;

/// <summary>Bounded reliable preparation protocol, not a second series simulation.</summary>
[Serializable]
public sealed class OnlinePreparationMessage
{
    public const int Protocol = 2;
    public int protocol = Protocol;
    public string kind;
    public string name;
    public int epoch, profile = -1;
}

[Serializable]
public sealed class OnlinePreparationSnapshot
{
    public int protocol = OnlinePreparationMessage.Protocol;
    public int revision, epoch, seat, round, survivor, previousSurvivor;
    public int map, mapChoice;
    public OnlinePreparationState.Stage stage;
    public string nameA, nameB;
    public bool connectedA, connectedB, acknowledgedA, acknowledgedB, readyA, readyB;
    public int profileA = -1, profileB = -1;
    public double startsAt;
    public bool LocalReady => seat == 1 ? readyA : readyB;
    public bool LocalAcknowledged => seat == 1 ? acknowledgedA : acknowledgedB;
    public string LocalName => seat == 1 ? nameA : nameB;
}
